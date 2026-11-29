using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Contracts.Common;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Ranks eligible sources for an exact claim without collecting evidence or granting authorization.</summary>
public sealed class EvidenceAuthorityRegistry
{
    private const int MaxRules = 512;
    private const int MaxEvidence = 512;
    private readonly AnalyticalCapabilityRegistry capabilities;
    private readonly FrozenDictionary<(Claim Claim, string Source), SourceRule> rules;

    public EvidenceAuthorityRegistry(AnalyticalCapabilityRegistry capabilities, int revision,
        IEnumerable<SourceRule> declarations)
    {
        ArgumentNullException.ThrowIfNull(capabilities);
        ArgumentNullException.ThrowIfNull(declarations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        this.capabilities = capabilities;
        Revision = revision;

        Dictionary<(Claim, string), SourceRule> registered = [];

        foreach (SourceRule rule in declarations.Take(MaxRules + 1))
        {
            if (registered.Count >= MaxRules || rule is null || !ValidClaim(rule.Claim) || !Token(rule.Source)
                || !ValidSchema(rule.Schema) || rule.RequiredProvenance is not (ProvenanceKind.ObservedFact or ProvenanceKind.DerivedFact)
                || rule.Precedence <= 0 || rule.StartsAt == default
                || (rule.EndsAt is { } end && end <= rule.StartsAt) || rule.MaxAge <= TimeSpan.Zero)
                throw new ArgumentException("Invalid or excessive evidence authority declarations.", nameof(declarations));

            var normalized = rule with { Claim = Normalize(rule.Claim), Source = Key(rule.Source) };

            if (!registered.TryAdd((normalized.Claim, normalized.Source), normalized))
                throw new ArgumentException("Duplicate source contract for an evidence authority claim.", nameof(declarations));
        }

        rules = registered.ToFrozenDictionary();
    }

    public int Revision { get; }

    public Assessment Assess(Query query, IReadOnlyList<EvidenceReceipt> observations)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(observations);

        if (query.PolicyRevision != Revision)
            return Unresolved(Reason.PolicyRevisionMismatch);

        if (!ValidQuery(query))
            return Unresolved(Reason.InvalidQuery);

        if (query.CapabilityEvidence is not { Observations: not null } proof
            || proof.Binding != query.AuthorizedBinding || proof.CloudResourceId != query.CloudResourceId)
            return Unresolved(Reason.CapabilityUnverified);

        Claim claim = Normalize(query.Claim);
        var capability = capabilities.Lookup(query.Capability, proof.Observations);

        if (capability.Applicability != AnalyticalCapability.Applicability.Applicable
            || capability.Evidence != AnalyticalCapability.EvidenceStatus.Complete
            || capability.Declaration is not { } declaration
            || !declaration.RelevantProperties.Contains(claim.Property, StringComparer.OrdinalIgnoreCase))
            return Unresolved(Reason.CapabilityUnverified);

        if (!rules.Values.Any(rule => rule.Claim == claim && IsActive(rule, query.AsOf)))
            return Unresolved(Reason.NoApplicableRule);

        if (observations.Count > MaxEvidence)
            return Unresolved(Reason.AmbiguousEvidence);

        var receipts = new Dictionary<string, (string Source, string Value)>(StringComparer.Ordinal);
        int? strongest = null;
        List<EvidenceReceipt> leaders = [];

        foreach (EvidenceReceipt evidence in observations)
        {
            if (!TryQualify(query, claim, evidence, out SourceRule? rule))
                continue;

            var attributed = (rule.Source, evidence.Value);

            if (receipts.TryGetValue(evidence.EvidenceReference, out var prior) && prior != attributed)
                return Unresolved(Reason.AmbiguousEvidence);

            receipts[evidence.EvidenceReference] = attributed;

            if (strongest is null || rule.Precedence < strongest)
            {
                strongest = rule.Precedence;
                leaders.Clear();
            }

            if (rule.Precedence == strongest)
                leaders.Add(evidence);
        }

        if (leaders.Count == 0)
            return Unresolved(Reason.NoEligibleEvidence);

        string value = leaders[0].Value;

        if (leaders.Any(row => !string.Equals(row.Value, value, StringComparison.Ordinal)))
            return Unresolved(Reason.EqualPrecedenceDisagreement);

        var references = leaders.Select(row => row.EvidenceReference).Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
        return new(Revision, Reason.Resolved, value, Array.AsReadOnly(references));
    }

    private bool TryQualify(Query query, Claim claim, EvidenceReceipt? evidence, [NotNullWhen(true)] out SourceRule? rule)
    {
        rule = null;

        if (evidence is null || evidence.Binding != query.AuthorizedBinding
            || evidence.CloudResourceId != query.CloudResourceId || !ValidClaim(evidence.Claim)
            || Normalize(evidence.Claim) != claim || !Token(evidence.Source)
            || !evidence.ProvenanceVerified || !evidence.CollectionPermissionVerified
            || evidence.Provenance is not (ProvenanceKind.ObservedFact or ProvenanceKind.DerivedFact)
            || evidence.Completeness != AnalyticalCapability.EvidenceStatus.Complete
            || !ValidBoundedValue(evidence.EvidenceReference) || !ValidBoundedValue(evidence.Value)
            || evidence.ObservedAt == default || evidence.ObservedAt > query.AsOf
            || evidence.ApplicableFrom == default || evidence.ApplicableFrom > query.AsOf
            || evidence.ApplicableUntil <= query.AsOf)
            return false;

        return rules.TryGetValue((claim, Key(evidence.Source)), out rule)
            && evidence.Provenance == rule.RequiredProvenance
            && SchemaMatches(rule.Schema, evidence.Schema) && IsActive(rule, query.AsOf)
            && query.AsOf - evidence.ObservedAt <= rule.MaxAge;
    }

    private Assessment Unresolved(Reason reason) => new(Revision, reason, null, []);

    private static bool ValidQuery(Query query) =>
        query.AuthorizedBinding is { Scope: not null, EvidenceFingerprint: { Length: 64 } digest }
        && digest.All(Uri.IsHexDigit) && query.CloudResourceId != Guid.Empty && query.AsOf != default
        && ValidClaim(query.Claim) && query.Capability is { } capability
        && capability.ExpectedModuleBuildId is Guid build && build != Guid.Empty
        && capability.Provider == query.Claim.Provider
        && string.Equals(capability.ResourceType, query.Claim.ResourceType, StringComparison.OrdinalIgnoreCase);

    private static bool IsActive(SourceRule rule, DateTimeOffset asOf) =>
        rule.StartsAt <= asOf && (rule.EndsAt is null || asOf < rule.EndsAt);

    private static Claim Normalize(Claim claim) => claim with
    {
        ResourceType = Key(claim.ResourceType),
        Property = Key(claim.Property),
    };

    private static bool ValidClaim(Claim? claim) =>
        claim is { Provider: CloudProvider.Azure or CloudProvider.Aws or CloudProvider.Gcp,
            State: AssertionState.Desired or AssertionState.Observed or AssertionState.Effective,
            Plane: EvidencePlane.ControlPlane or EvidencePlane.DataPlane }
        && Token(claim.ResourceType, allowSlash: true) && Token(claim.Property);

    private static bool ValidSchema(AnalyticalCapability.EvidenceSchema? schema) =>
        schema is { Revision: > 0 } && Token(schema.Id);

    private static bool SchemaMatches(AnalyticalCapability.EvidenceSchema expected, AnalyticalCapability.EvidenceSchema? actual) =>
        actual is not null && expected.Revision == actual.Revision
        && string.Equals(expected.Id, actual.Id, StringComparison.OrdinalIgnoreCase);

    private static bool Token(string? token, bool allowSlash = false) =>
        token is { Length: > 0 and <= 192 } && token.All(c =>
            char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' || (allowSlash && c == '/'));

    private static bool ValidBoundedValue(string? value) =>
        value is { Length: > 0 and <= 1_024 } && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    private static string Key(string value) => value.ToLowerInvariant();
}
