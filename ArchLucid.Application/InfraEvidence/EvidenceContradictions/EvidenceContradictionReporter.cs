using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Projects only scoped competing evidence and routes qualifying cases through the existing engineering queue.</summary>
public sealed class EvidenceContradictionReporter(ICoverageEngineeringRepository engineering)
{
    internal const string ReviewProjectionProperty = "evidenceContradiction.review.v1";

    public sealed record EvidencePin(ResourceAnalysisCoverage.Binding Binding, Guid AssessmentId, Guid EvidenceArtifactId);

    public EvidenceContradictionReport? Build(EvidenceAuthority.Query authorized, Reconciliation.Result result,
        FindingSeverity plausibleSeverity, ConsequenceMateriality materiality)
    {
        ArgumentNullException.ThrowIfNull(authorized);
        ArgumentNullException.ThrowIfNull(result);

        if (authorized.AuthorizedBinding is not { Scope: not null, EvidenceFingerprint: { Length: 64 } digest }
            || !digest.All(Uri.IsHexDigit) || authorized.CloudResourceId == Guid.Empty || authorized.Claim is null
            || result.Outcome is not (Reconciliation.Outcome.Inconclusive or Reconciliation.Outcome.NotTestable)
            || result.SupportedValue is not null || result.AsOf == default || authorized.AsOf == default
            || !ClaimToken(authorized.Claim.ResourceType, 128) || !ClaimToken(authorized.Claim.Property, 192)
            || plausibleSeverity is not (FindingSeverity.Info or FindingSeverity.Warning or FindingSeverity.Error or FindingSeverity.Critical)
            || materiality is not (ConsequenceMateriality.Unknown or ConsequenceMateriality.Limited
                or ConsequenceMateriality.Significant or ConsequenceMateriality.Critical))
            return null;

        string? product = authorized.Capability?.Release?.Engine?.Product switch
        {
            AnalyticalCapability.Product.ArchLucid => "authority",
            AnalyticalCapability.Product.SecureNow => "securenow",
            _ => null,
        };

        if (product is null)
            return null;

        var interpretations = result.Original.Conflicts.SelectMany(pair =>
        {
            var first = pair.First.Observations;
            var second = pair.Second.Observations;

            if (pair.OverlapFrom > authorized.AsOf || pair.OverlapUntil <= authorized.AsOf
                || first.Count == 0 || second.Count == 0 || !first.All(IsScoped) || !second.All(IsScoped))
                return Enumerable.Empty<ContradictionInterpretation>();

            return first.Concat(second).Select(row =>
            {
                var claim = row.Canonical!;
                var stamps = result.Versions.Where(stamp => stamp.EvidenceReference == claim.EvidenceReference
                    && stamp.ObservedAt == claim.ObservedAt && stamp.AppliesFrom == claim.ApplicableFrom
                    && stamp.AppliesUntil == claim.ApplicableUntil).Select(stamp => stamp.Version)
                    .Distinct(StringComparer.Ordinal).Take(2).ToArray();
                return new ContradictionInterpretation(claim.Value, claim.Source, claim.Provenance, claim.EvidenceReference,
                    Array.AsReadOnly(row.Original.Lineage.ToArray()), claim.ObservedAt, claim.ApplicableFrom, claim.ApplicableUntil,
                    stamps.Length == 1 ? stamps[0] : null);
            });
        }).GroupBy(row => (row.Value, row.Source, row.EvidenceReference, row.From, row.Until))
            .Select(group => group.First()).OrderBy(row => row.Source, StringComparer.Ordinal)
            .ThenBy(row => row.EvidenceReference, StringComparer.Ordinal).ToArray();

        if (interpretations.Select(row => row.Value).Distinct(StringComparer.Ordinal).Take(2).Count() < 2)
            return null;

        var priority = plausibleSeverity == FindingSeverity.Critical || materiality == ConsequenceMateriality.Critical
            ? ContradictionPriority.UrgentReview
            : plausibleSeverity == FindingSeverity.Error || materiality == ConsequenceMateriality.Significant
                ? ContradictionPriority.Review : ContradictionPriority.Monitor;

        var identity = authorized.Claim;
        string key = Hash($"contradiction/v1|{product}|{authorized.CloudResourceId:N}|{identity.Provider}|"
            + $"{identity.ResourceType.ToLowerInvariant()}|{identity.Property.ToLowerInvariant()}|{identity.State}|{identity.Plane}");
        return new(authorized.AuthorizedBinding, authorized.CloudResourceId, identity, key, product, priority,
            plausibleSeverity, materiality, result.AsOf, Array.AsReadOnly(interpretations));

        bool IsScoped(ArchLucid.Application.ArchitectureIntelligence.ScopedEvidenceAssertions.Observation row) =>
            row.Canonical is { } claim && claim.Binding == authorized.AuthorizedBinding
            && row.Original.Binding == authorized.AuthorizedBinding && claim.CloudResourceId == authorized.CloudResourceId
            && row.Original.CloudResourceId == authorized.CloudResourceId && SameClaim(claim.Claim, authorized.Claim)
            && claim.ObservedAt <= authorized.AsOf && claim.ApplicableFrom <= authorized.AsOf
            && claim.ApplicableUntil > authorized.AsOf && ValueToken(claim.Value);
    }

    internal async Task RouteAsync(EvidenceAuthority.Query authorized, Reconciliation.Result result,
        FindingSeverity plausibleSeverity, ConsequenceMateriality materiality, EvidencePin evidence, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ct.ThrowIfCancellationRequested();
        var report = Build(authorized, result, plausibleSeverity, materiality);

        if (report is null || report.Priority == ContradictionPriority.Monitor || evidence.Binding != report.Binding
            || evidence.AssessmentId == Guid.Empty || evidence.EvidenceArtifactId == Guid.Empty)
            return;

        var signal = new CoverageEngineeringSignal(report.SubjectKey, report.Product, report.Claim.ResourceType.ToLowerInvariant(),
            CoverageEngineeringSignalPolicy.ContradictionDimension, null, CoverageEngineeringSignalPolicy.UnresolvedContradiction,
            null, "evidence-authority-unresolved", evidence.AssessmentId, evidence.EvidenceArtifactId, report.AsOf.UtcDateTime,
            report.Priority == ContradictionPriority.UrgentReview ? 3 : 2);
        await engineering.ObserveAsync(report.Binding.Scope.Project, signal, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// The product caller resolves the authorized pin from the existing scoped read. Engineering case visibility
    /// requires a separate authorization decision. This read never creates cases or changes either record.
    /// </summary>
    public async Task<PinnedEvidenceContradictionReview?> ReadPinnedReviewAsync(PinnedEvidenceContradiction? pinned,
        EvidencePin authorizedPin, bool reviewerMayReadEngineeringCases, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(authorizedPin);
        ct.ThrowIfCancellationRequested();

        if (pinned is null || pinned.Pin != authorizedPin)
            return null;

        Guid? caseId = reviewerMayReadEngineeringCases
            ? await engineering.FindOpenContradictionCaseIdAsync(authorizedPin.Binding.Scope.Project, pinned.SubjectKey,
                pinned.Product, authorizedPin.AssessmentId, authorizedPin.EvidenceArtifactId, ct).ConfigureAwait(false)
            : null;

        return new(authorizedPin.AssessmentId, authorizedPin.EvidenceArtifactId, pinned.ResourceId, EvidenceContradictionReport.Unresolved,
            pinned.Observations, caseId == Guid.Empty ? null : caseId);
    }

    /// <summary>Only building Authority snapshots may accept notes; sealed findings are never rewritten.</summary>
    public static bool ApplyToUnsealedFindings(
        FindingsSnapshot snapshot,
        EvidenceContradictionReport report,
        EvidencePin evidence,
        string? recordedDigest = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(evidence);

        if (report.Product != "authority" || snapshot.GenerationStatus != FindingsSnapshotGenerationStatus.Generating
            || !snapshot.HasRecordedGenerationStatus || snapshot.FindingsSnapshotId == Guid.Empty || snapshot.RunId == Guid.Empty
            || snapshot.RunId != evidence.AssessmentId || evidence.Binding != report.Binding || evidence.EvidenceArtifactId == Guid.Empty)
            return false;

        Finding note = ToAdvisoryFinding(report);

        if (recordedDigest is not null)
            EvidenceContradictionRetainedPinProperty.Attach(note, evidence, recordedDigest);

        if (!snapshot.ChecklistCoverage.Exists(row => row.FindingId == note.FindingId))
            snapshot.ChecklistCoverage.Add(note);

        snapshot.ResourceAnalysisCoverageIncomplete = true;

        if (report.Claim.Provider == CloudProvider.Azure
            && report.Claim.State == EvidenceAuthority.AssertionState.Observed
            && report.Claim.Plane == EvidenceAuthority.EvidencePlane.ControlPlane)
        {
            if (string.Equals(report.Claim.ResourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase)
                && string.Equals(report.Claim.Property, DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess, StringComparison.OrdinalIgnoreCase))
            {
                AttachResourceCoverage(snapshot, report, "Azure Storage account", DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess);
            }
            else if (string.Equals(report.Claim.ResourceType, "Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase)
                && string.Equals(report.Claim.Property, DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess, StringComparison.OrdinalIgnoreCase))
            {
                AttachResourceCoverage(snapshot, report, "Azure SQL logical server", DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess);
            }
        }

        return true;
    }

    private static void AttachResourceCoverage(FindingsSnapshot snapshot, EvidenceContradictionReport report,
        string resourceName, string dimension)
    {
        var existing = snapshot.ResourceCoverage;
        Guid inventory = report.Binding.Scope.SnapshotId;

        if (existing is not null
            && (existing.Schema != ResourceAnalysisCoverageProjection.Schema || existing.EvidenceArtifactId != inventory))
            return;

        const string state = "partial";
        const string reason = AuthorityAnalysisCoverage.EvidenceConflictReasonCode;
        string resourceId = report.ResourceId.ToString("D");
        ResourceAnalysisCoverageRow conflict = new(resourceId, resourceName, report.Claim.ResourceType,
            dimension, state, reason, null, null, null);
        IReadOnlyList<ResourceAnalysisCoverageRow> priorRows = existing?.Rows ?? [];

        if (priorRows.Any(row => row.Reason == reason && row.ResourceId == resourceId && row.Dimension == dimension))
            return;

        var rows = priorRows.Prepend(conflict).Take(ResourceAnalysisCoverageProjection.MaximumVisibleRows).ToArray();
        var counts = existing is null ? new Dictionary<string, int>(StringComparer.Ordinal) : new(existing.Counts, StringComparer.Ordinal);
        counts[state] = counts.GetValueOrDefault(state) + 1;
        snapshot.ResourceCoverage = new(ResourceAnalysisCoverageProjection.Schema, AnalysisCoverageStates.Incomplete,
            inventory, counts, (existing?.OmittedRows ?? 0) + priorRows.Count + 1 - rows.Length, rows);
    }

    public static Finding ToAdvisoryFinding(EvidenceContradictionReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var finding = new Finding
        {
            FindingId = Hash($"contradiction-note/v1|{report.Binding.Scope.SnapshotId:N}|{report.SubjectKey}"),
            FindingType = AuthorityAnalysisCoverage.ScopedContradictionFindingType,
            PolicyRuleId = AuthorityAnalysisCoverage.ScopedContradictionRuleId,
            EngineType = "evidence-reconciliation",
            Category = "Evidence",
            Severity = FindingSeverity.Info,
            Classification = FindingClassification.ChecklistCoverage,
            EnforcementTier = FindingEnforcementTier.Advisory,
            Title = report.Status,
            Rationale = report.ExportNotice,
        };

        // Keep only the bounded scoped observations needed by the review, not original payloads or credentials.
        if (report.Interpretations.Count is >= 2 and <= 32
            && report.Interpretations.All(row => ReviewReference(row.Source) && ReviewReference(row.EvidenceReference)))
        {
            finding.Properties[ReviewProjectionProperty] = JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                observations = report.Interpretations.Select(row => new
                {
                    value = row.Value,
                    source = row.Source,
                    evidenceReference = row.EvidenceReference,
                    provenance = row.Provenance.ToString(),
                }),
                nextStep = EvidenceContradictionReport.NextStep,
            });
        }

        return finding;
    }

    private static bool ReviewReference(string value) => value is { Length: > 0 and <= 256 }
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':' or '/')
        && !value.Contains("://", StringComparison.Ordinal);

    private static bool SameClaim(EvidenceAuthority.Claim a, EvidenceAuthority.Claim b) =>
        a.Provider == b.Provider && a.State == b.State && a.Plane == b.Plane
        && string.Equals(a.ResourceType, b.ResourceType, StringComparison.OrdinalIgnoreCase)
        && string.Equals(a.Property, b.Property, StringComparison.OrdinalIgnoreCase);

    private static bool ClaimToken(string? value, int limit) =>
        value is { Length: > 0 } && value.Length <= limit
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or '/');

    private static bool ValueToken(string? value) =>
        value is "true" or "false" or "secured-by-perimeter"
        || (value is { Length: > 0 and <= 64 } && value.Any(char.IsAsciiDigit)
            && value.All(c => char.IsAsciiDigit(c) || c == '.'));

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
