using System.Globalization;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using static ArchLucid.Application.ArchitectureIntelligence.ScopedEvidenceAssertions;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed partial class EvidenceValidationPipeline
{
    private const int MaxAssertions = 256;
    private const int MaxLineage = 32;

    /// <summary>Compares verified evidence in its recorded scope. Does not rank sources or call an LLM.</summary>
    public Report DetectContradictions(ResourceAnalysisCoverage.Binding authorized,
        IReadOnlyList<Assertion> assertions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authorized);
        ArgumentNullException.ThrowIfNull(assertions);
        cancellationToken.ThrowIfCancellationRequested();

        if (authorized.Scope is null || authorized.EvidenceFingerprint is not { Length: 64 } digest
            || !digest.All(Uri.IsHexDigit) || assertions.Count > MaxAssertions)
            return new(Status.InvalidBatch, [], []);

        List<Observation> rows = [];

        foreach (Assertion? assertion in assertions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Reject out-of-scope assertions before inspecting their source metadata or values.

            if (assertion is null || assertion.Binding != authorized)
                continue;

            rows.Add(NormalizeAssertion(assertion));
        }

        QuarantineAmbiguousReceipts(rows);
        List<Conflict> conflicts = [];
        List<EvidenceGroup> comparableGroups = [];
        bool compared = false;

        foreach (var subject in rows.Where(row => row.Canonical is not null)
                     .GroupBy(row => (row.Canonical!.CloudResourceId, row.Canonical.Claim))
                     .OrderBy(group => group.Key.CloudResourceId)
                     .ThenBy(group => group.Key.Claim.Provider)
                     .ThenBy(group => group.Key.Claim.ResourceType, StringComparer.Ordinal)
                     .ThenBy(group => group.Key.Claim.Property, StringComparer.Ordinal)
                     .ThenBy(group => group.Key.Claim.State)
                     .ThenBy(group => group.Key.Claim.Plane))
        {
            // Collapse duplicate meanings without collapsing their references or imputing a longer interval.
            var groups = subject.GroupBy(row => (row.Canonical!.Value, row.Canonical.ApplicableFrom, row.Canonical.ApplicableUntil))
                .Select(group => (group.Key, Members: DescribeOrigins(Freeze(group))))
                .OrderBy(group => group.Key.ApplicableFrom).ThenBy(group => group.Key.ApplicableUntil)
                .ThenBy(group => group.Key.Value, StringComparer.Ordinal).ToArray();
            comparableGroups.AddRange(groups.Select(group => group.Members));
            compared |= groups.Any(group => group.Members.Observations
                .Select(row => row.Original.EvidenceReference).Distinct(StringComparer.Ordinal).Skip(1).Any());

            for (int i = 0; i < groups.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var left = groups[i];

                for (int j = i + 1; j < groups.Length; j++)
                {
                    var right = groups[j];

                    if (right.Key.ApplicableFrom >= left.Key.ApplicableUntil)
                        break;

                    compared = true;

                    if (left.Key.Value == right.Key.Value)
                        continue;

                    var end = left.Key.ApplicableUntil < right.Key.ApplicableUntil
                        ? left.Key.ApplicableUntil : right.Key.ApplicableUntil;
                    var dependencies = Freeze(left.Members.Observations.Concat(right.Members.Observations)
                        .SelectMany(row => row.Original.Lineage.Prepend(row.Original.EvidenceReference))
                        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
                    conflicts.Add(new(left.Members, right.Members, right.Key.ApplicableFrom, end, dependencies));
                }
            }
        }

        Status status = conflicts.Count > 0 ? Status.Conflict
            : rows.Count == 0 || rows.Any(row => row.Canonical is null) ? Status.Incomplete
            : compared ? Status.NoConflictObserved : Status.Incomparable;
        return new(status, Freeze(rows), Freeze(conflicts)) { ComparableGroups = Freeze(comparableGroups) };
    }

    private static EvidenceGroup DescribeOrigins(IReadOnlyList<Observation> observations)
    {
        // A citation reused with inconsistent or unknown origin cannot establish a measurement.
        var measurements = observations.GroupBy(row => row.Original.EvidenceReference, StringComparer.Ordinal)
            .Select(rows => (Origins: rows.Select(row => ReadOrigin(row.Original.Origin)).Distinct().Take(2).ToArray(),
                Dependencies: rows.SelectMany(row => row.Original.Lineage).Append(rows.Key)))
            .Where(receipt => receipt.Origins is [not null])
            .GroupBy(receipt => receipt.Origins[0]!)
            .Select(group => (Origin: group.Key,
                Dependencies: group.SelectMany(receipt => receipt.Dependencies).ToHashSet(StringComparer.Ordinal)))
            .ToArray();

        bool independent = false;
        for (int i = 0; i < measurements.Length && !independent; i++)
        {
            for (int j = i + 1; j < measurements.Length; j++)
            {
                if (measurements[i].Origin.Producer != measurements[j].Origin.Producer
                    && !measurements[i].Dependencies.Overlaps(measurements[j].Dependencies))
                {
                    independent = true;
                    break;
                }
            }
        }

        return new(observations) { KnownMeasurementCount = measurements.Length, IndependentlyCorroborated = independent };
    }

    private static MeasurementOrigin? ReadOrigin(MeasurementOrigin? origin) =>
        origin is not null && Token(origin.Producer) && ValidText(origin.ObservationKey, 512)
            && origin.ObservationKey == origin.ObservationKey.Trim()
            && !string.Equals(origin.Producer, "unknown", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(origin.Producer, "unspecified", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(origin.ObservationKey, "unknown", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(origin.ObservationKey, "unspecified", StringComparison.OrdinalIgnoreCase)
            ? origin with { Producer = origin.Producer.ToLowerInvariant() }
            : null;

    private static void QuarantineAmbiguousReceipts(List<Observation> rows)
    {
        var ambiguous = rows.Where(row => row.Canonical is not null)
            .GroupBy(row => (row.Original.EvidenceReference, row.Original.CloudResourceId, row.Canonical!.Claim))
            .Where(group => group.Select(row => (row.Canonical!.Source, row.Canonical.Schema, row.Canonical.Provenance,
                row.Canonical.Value, row.Canonical.ObservedAt, row.Canonical.ApplicableFrom, row.Canonical.ApplicableUntil))
                .Distinct().Skip(1).Any())
            .Select(group => group.Key).ToHashSet();

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];

            if (row.Canonical is { } canonical
                && ambiguous.Contains((row.Original.EvidenceReference, row.Original.CloudResourceId, canonical.Claim)))
                rows[i] = row with { Qualification = Qualification.AmbiguousReceipt, Canonical = null };
        }
    }

    private static Observation NormalizeAssertion(Assertion original)
    {
        if (original.Lineage is not { Count: <= MaxLineage }
            || original.Lineage.Any(reference => !ValidText(reference, 512)))
            return new(original with { Lineage = [] }, Qualification.Unverified, null);

        var row = original with { Lineage = Freeze(original.Lineage) };

        if (row.CloudResourceId == Guid.Empty || !Token(row.Source) || !ValidText(row.EvidenceReference, 512)
            || row.Schema is not { Revision: > 0 } || !Token(row.Schema.Id)
            || !row.ProvenanceVerified || !row.CollectionPermissionVerified
            || row.Provenance is not (ProvenanceKind.ObservedFact or ProvenanceKind.DerivedFact)
            || row.Completeness != AnalyticalCapability.EvidenceStatus.Complete)
            return new(row, Qualification.Unverified, null);

        if (row.ObservedAt == default || row.ApplicableFrom == default || row.ApplicableUntil <= row.ApplicableFrom)
            return new(row, Qualification.InvalidInterval, null);

        if (!TryNormalizeClaim(row.Claim, out var claim, out var kind))
            return new(row, Qualification.UnsupportedProperty, null);

        string? value = NormalizeValue(row.Value, kind);

        if (value is null)
            return new(row, Qualification.UnknownValue, null);

        var receipt = new EvidenceAuthority.EvidenceReceipt(row.Binding, row.CloudResourceId, claim, row.Source.ToLowerInvariant(),
            row.Schema with { Id = row.Schema.Id.ToLowerInvariant() }, row.Provenance, row.EvidenceReference, value,
            row.ProvenanceVerified, row.CollectionPermissionVerified, row.Completeness, row.ObservedAt,
            row.ApplicableFrom, row.ApplicableUntil);
        return new(row, Qualification.Comparable, receipt);
    }

    private static bool TryNormalizeClaim(EvidenceAuthority.Claim? claim,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EvidenceAuthority.Claim? canonical, out ValueKind type)
    {
        canonical = null;
        type = ValueKind.Unknown;

        if (claim is not { Provider: CloudProvider.Azure,
            State: EvidenceAuthority.AssertionState.Desired or EvidenceAuthority.AssertionState.Observed or EvidenceAuthority.AssertionState.Effective,
            Plane: EvidenceAuthority.EvidencePlane.ControlPlane or EvidenceAuthority.EvidencePlane.DataPlane }
            || !ValidText(claim.ResourceType, 192) || !ValidText(claim.Property, 192))
            return false;

        string resource = claim.ResourceType.Trim().ToLowerInvariant();
        string property = claim.Property.Trim().ToLowerInvariant();
        const string storageAccount = "microsoft.storage/storageaccounts";
        const string sqlServer = "microsoft.sql/servers";
        const string storageBlobService = "microsoft.storage/storageaccounts/blobservices";
        string? logical = null;

        if (resource == storageAccount && property is "allowblobpublicaccess" or "properties.allowblobpublicaccess"
            or "tf.allow_blob_public_access" or "tf.allowblobpublicaccess" or "tf.allow_nested_items_to_be_public")
        {
            logical = DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess;
            type = ValueKind.Boolean;
        }
        else if (resource is storageAccount or sqlServer && property is "publicnetworkaccess" or "properties.publicnetworkaccess"
            or "tf.public_network_access" or "tf.public_network_access_enabled" or "tf.publicnetworkaccess"
            or "enablepublicnetworkaccess" or "properties.enablepublicnetworkaccess")
        {
            logical = DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess;
            type = ValueKind.NetworkAccess;
        }
        else if (resource == storageBlobService && property is "deleteretentionpolicy.days" or "properties.deleteretentionpolicy.days")
        {
            logical = "deleteRetentionPolicy.days";
            type = ValueKind.Duration;
        }

        if (logical is null)
            return false;

        canonical = claim with { ResourceType = resource, Property = logical };
        return true;
    }

    private static string? NormalizeValue(RawValue? value, ValueKind kind)
    {
        if (value is null || !ValidText(value.Text, 128))
            return null;

        string text = value.Text!.Trim().ToLowerInvariant();

        if (kind == ValueKind.Duration && value.Kind == ValueKind.Duration && ValidText(value.Unit, 8))
        {
            decimal multiplier = value.Unit?.Trim().ToLowerInvariant() switch
            {
                "d" => 86_400m, "h" => 3_600m, "min" => 60m, "s" => 1m, _ => 0m,
            };
            // Bound arithmetic and compare exact decimal seconds, without implicit units or rounding.

            if (multiplier == 0m || text.Count(char.IsAsciiDigit) > 18
                || !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number))
                return null;

            return (number * multiplier).ToString("0.############################", CultureInfo.InvariantCulture);
        }

        if (value.Unit is not null || (kind == ValueKind.Boolean && value.Kind != ValueKind.Boolean)
            || (kind == ValueKind.NetworkAccess && value.Kind is not (ValueKind.NetworkAccess or ValueKind.Boolean))
            || kind == ValueKind.Duration)
            return null;

        return text switch
        {
            "true" or "enabled" => "true",
            "false" or "disabled" => "false",
            "securedbyperimeter" when kind == ValueKind.NetworkAccess && value.Kind == ValueKind.NetworkAccess => "secured-by-perimeter",
            _ => null,
        };
    }

    private static bool ValidText(string? value, int limit) =>
        value is { Length: > 0 } && value.Length <= limit && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    private static bool Token(string? value) =>
        value is { Length: > 0 and <= 192 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> items) => Array.AsReadOnly(items.ToArray());
}
