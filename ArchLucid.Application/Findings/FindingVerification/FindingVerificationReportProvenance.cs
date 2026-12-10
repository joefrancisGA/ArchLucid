using System.Globalization;
using System.Text.Json;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using FindingPropertyKeys = ArchLucid.Contracts.Findings.FindingPropertyKeys;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Findings.FindingVerification;

internal static class FindingVerificationReportProvenance
{
    internal static Dictionary<string, Finding> SourceFindings(
        ScopeContext scope, FindingVerificationReportRecord report, RunDetailDto? detail)
    {
        var findings = new Dictionary<string, Finding>(StringComparer.OrdinalIgnoreCase);
        if (report.TenantId != scope.TenantId || report.WorkspaceId != scope.WorkspaceId ||
            report.ScopeProjectId != scope.ProjectId || detail is null || detail.Run?.RunId != report.RunId ||
            detail.FindingsSnapshot is not { } snapshot || snapshot.FindingsSnapshotId != report.SourceFindingsSnapshotId ||
            string.IsNullOrWhiteSpace(report.SourceManifestHash) ||
            !string.Equals(detail.GoldenManifest?.ManifestHash, report.SourceManifestHash, StringComparison.Ordinal) ||
            report.SourceFindingsSnapshotId == Guid.Empty ||
            detail.GoldenManifest?.FindingsSnapshotId != report.SourceFindingsSnapshotId)
            return findings;

        // Ambiguous IDs must not join otherwise valid evidence to a different finding.
        foreach (var group in snapshot.Findings.Concat(snapshot.ChecklistCoverage)
                     .Where(finding => !string.IsNullOrWhiteSpace(finding.FindingId))
                     .GroupBy(finding => finding.FindingId, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Take(2).Count() == 1)
                findings.Add(group.Key, group.First());
        }

        return findings;
    }

    internal static FindingVerificationProvenance? ForFinding(
        ScopeContext scope, FindingVerificationReportRecord report, Finding? finding, DateTime sourceCreatedUtc)
    {
        if (finding?.Properties is not { } properties)
            return null;

        var agent = AuthorityFindingAuthorityGate.IsAgentResultFinding(finding);
        string[] keys =
        [
            AuthorityFindingAuthorityGate.InventoryVerificationProperty,
            AuthorityFindingAuthorityGate.StorageTlsVerificationProperty,
            AuthorityFindingAuthorityGate.StorageSharedKeyVerificationProperty,
            AgentInventoryFindingReceipt.PropertyKey,
        ];
        if (keys.Count(properties.ContainsKey) != 1)
            return null;

        if (agent)
            return AuthorityFindingAuthorityGate.ReadAgentInventoryReceipt(finding) is { } receipt
                ? InventoryVerificationProvenanceProjection.FromAgentReceipt(scope, finding.FindingId, report.RunId,
                    report.SourceFindingsSnapshotId, receipt, sourceCreatedUtc) : null;

        if (!AuthorityFindingAuthorityGate.RequiresIndependentVerification(finding))
            return null;

        var probe = new InventoryFalsificationProbe(InventoryFalsificationOutcome.SurvivedWithinTestedScope,
            "Exact Azure inventory setting", null);
        Guid snapshot;

        if (Read<PublicNetworkAccessVerification>(properties, keys[0]) is
            { Outcome: PublicNetworkAccessVerificationOutcome.Verified, SnapshotId: Guid networkSnapshot } network &&
            finding.Title == ScopedPublicNetworkAccessVerifier.Title(network.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.ResourceProperty, network.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.SnapshotProperty, networkSnapshot))
        {
            snapshot = networkSnapshot;
            probe = probe with { Verification = network };
        }
        else if (Read<StorageMinimumTlsVerification>(properties, keys[1]) is
            { Outcome: StorageMinimumTlsOutcome.Verified, SnapshotId: Guid tlsSnapshot } tls &&
            finding.Title == ScopedPublicNetworkAccessVerifier.StorageTlsTitle(tls.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.StorageTlsResourceProperty, tls.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.StorageTlsSnapshotProperty, tlsSnapshot))
        {
            snapshot = tlsSnapshot;
            probe = probe with { StorageMinimumTls = tls };
        }
        else if (Read<StorageSharedKeyVerification>(properties, keys[2]) is
            { Outcome: StorageSharedKeyVerificationOutcome.Verified, SnapshotId: Guid keySnapshot } key &&
            finding.Title == ScopedPublicNetworkAccessVerifier.StorageSharedKeyTitle(key.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.StorageSharedKeyResourceProperty, key.CloudResourceId) &&
            Bound(properties, ScopedPublicNetworkAccessVerifier.StorageSharedKeySnapshotProperty, keySnapshot))
        {
            snapshot = keySnapshot;
            probe = probe with { StorageSharedKeyAccess = key };
        }
        else
        {
            return null;
        }

        return InventoryVerificationProvenanceProjection.FromProbe(scope, VerificationSubjectKind.Finding,
            finding.FindingId, report.SourceFindingsSnapshotId, snapshot, probe, sourceCreatedUtc);
    }

    internal static IReadOnlyList<FindingVerificationProvenance> CollectForReport(
        ScopeContext scope,
        FindingVerificationReportRecord report,
        Finding? finding,
        DateTime sourceCreatedUtc,
        IndependentFindingVerificationReceipt? independentAssessment)
    {
        if (finding is null)
        {
            return Array.Empty<FindingVerificationProvenance>();
        }

        List<FindingVerificationProvenance> records = [];
        void TryAdd(FindingVerificationProvenance? candidate)
        {
            if (candidate is null || records.Any(existing => ProvenanceEquals(existing, candidate)))
            {
                return;
            }

            records.Add(candidate);
        }

        TryAdd(ForFinding(scope, report, finding, sourceCreatedUtc));
        TryAdd(ReadStoredProvenance(scope, report, finding));
        TryAdd(MatchIndependentAssessment(scope, report, finding.FindingId, finding, independentAssessment));

        return records;
    }

    internal static FindingVerificationProvenance? MatchIndependentAssessment(
        ScopeContext scope,
        FindingVerificationReportRecord report,
        string resultId,
        Finding? source,
        IndependentFindingVerificationReceipt? receipt)
    {
        if (source is null || receipt?.Provenance is not
            { Method: VerificationMethodKind.IndependentModel, Independence: VerificationIndependenceKind.Independent,
              SubjectKind: VerificationSubjectKind.Finding } proof)
        {
            return null;
        }

        return proof.TenantId == scope.TenantId && proof.WorkspaceId == scope.WorkspaceId
            && proof.ProjectId == scope.ProjectId && proof.SourceSnapshotId == report.SourceFindingsSnapshotId
            && string.Equals(proof.SubjectId, source.FindingId, StringComparison.Ordinal)
            && string.Equals(proof.SubjectId, resultId, StringComparison.Ordinal)
            ? proof : null;
    }

    internal static FindingVerificationReportResponse MapResponse(
        ScopeContext scope, FindingVerificationReportRecord report, RunDetailDto? detail)
    {
        var findings = SourceFindings(scope, report, detail);
        return new()
        {
            ReportId = report.ReportId,
            RunId = report.RunId,
            SourceManifestHash = report.SourceManifestHash,
            ReportHash = report.ReportHash,
            VerificationFindingsSnapshotId = report.VerificationFindingsSnapshotId,
            CreatedUtc = report.CreatedUtc,
            Results = report.Results.Select(row =>
            {
                findings.TryGetValue(row.FindingId, out Finding? finding);
                var provenance = CollectForReport(scope, report, finding,
                    detail?.FindingsSnapshot?.CreatedUtc ?? default, independentAssessment: null);
                return new FindingVerificationResultResponse
                {
                    FindingId = row.FindingId,
                    Status = row.Status,
                    TraceText = row.TraceText,
                    // Only the canonical inventory receipt can supply deterministic evidence.
                    VerificationProvenance = provenance.FirstOrDefault(
                        static proof => proof.Method == VerificationMethodKind.DeterministicEvidence),
                    VerificationProvenanceRecords = provenance.Count == 0 ? null : provenance,
                };
            }).ToList(),
        };
    }

    internal static string? FormatStandaloneEvidenceSentence(FindingVerificationProvenance? proof, Finding? finding)
    {
        if (proof is null || proof.SchemaVersion != FindingVerificationProvenance.CurrentSchemaVersion ||
            proof.Method != VerificationMethodKind.DeterministicEvidence ||
            proof.Independence != VerificationIndependenceKind.Independent ||
            proof.Outcome != VerificationEvidenceOutcome.Supported ||
            proof.CapturedUtc is not DateTime captured || captured.Kind != DateTimeKind.Utc ||
            proof.CloudResourceId is not Guid resourceId || resourceId == Guid.Empty ||
            proof.PropertyKey is not { Length: > 0 } property || proof.ObservedValue is not { Length: > 0 } observed)
        {
            return null;
        }

        string asset = ResolveStandaloneAssetLabel(finding, resourceId);
        string capturedAt = FormatStandaloneCaptureTime(captured);

        return property switch
        {
            "publicNetworkAccess" when string.Equals(observed, "Disabled", StringComparison.OrdinalIgnoreCase) =>
                $"Azure inventory recorded public network access as disabled on {asset} at {capturedAt}. Live connectivity was not tested.",
            "minimumTlsVersion" when string.Equals(observed, "1.2", StringComparison.OrdinalIgnoreCase) =>
                $"Azure inventory recorded minimum TLS 1.2 for Azure Storage {asset} at {capturedAt}. Live protocol enforcement was not tested.",
            "allowSharedKeyAccess" when string.Equals(observed, "false", StringComparison.OrdinalIgnoreCase) =>
                $"Azure inventory recorded shared key access as disabled for Azure Storage {asset} at {capturedAt}. Live authentication was not tested.",
            _ => null,
        };
    }

    internal static string? Format(FindingVerificationProvenance? proof)
    {
        if (proof is null || proof.SchemaVersion != FindingVerificationProvenance.CurrentSchemaVersion)
            return null;

        string label = proof.Method switch
        {
            VerificationMethodKind.SelfCheck => "Self-check (not independent)",
            VerificationMethodKind.IndependentModel when proof.Independence == VerificationIndependenceKind.Independent
                => "Independent model assessment",
            VerificationMethodKind.IndependentModel => "Model assessment (independence not established)",
            VerificationMethodKind.HumanAdjudication => "Human adjudication",
            VerificationMethodKind.DeterministicEvidence when proof.Independence == VerificationIndependenceKind.Independent
                => "Independent deterministic verification",
            VerificationMethodKind.DeterministicEvidence => "Deterministic verification (independence not established)",
            _ => "Verification method unknown",
        };
        string version = string.IsNullOrWhiteSpace(proof.VerifierVersion) ? "version not recorded" : proof.VerifierVersion;
        string scope = $"Scope {proof.TenantId:D} / {proof.WorkspaceId:D} / {proof.ProjectId:D}. ";
        string evidence = proof.Method == VerificationMethodKind.DeterministicEvidence && proof.CloudResourceId.HasValue
            ? $"Azure inventory snapshot {proof.EvidenceSnapshotId?.ToString("D") ?? "not recorded"}, resource {proof.CloudResourceId:D}, inventory row {proof.EvidenceRowId?.ToString("D") ?? "not recorded"}. "
            : $"Evidence snapshot {proof.EvidenceSnapshotId?.ToString("D") ?? "not recorded"}, evidence row {proof.EvidenceRowId?.ToString("D") ?? "not recorded"}. ";
        string freshness =
            $"Captured {proof.CapturedUtc:O}, maximum capture age at verification: {proof.MaximumCaptureAgeHours} hours. ";
        string coverage = proof.PropertyKey is { Length: > 0 } property
            ? $"Coverage: {property}={proof.ObservedValue}. " : string.Empty;
        string limits = proof.Method == VerificationMethodKind.DeterministicEvidence
            ? string.Empty : "Not deterministic proof. ";

        return $"{label} ({version}). {evidence}{scope}"
            + $"Source {proof.SubjectKind} {proof.SubjectId}, snapshot {proof.SourceSnapshotId:D}. Outcome: {proof.Outcome}. "
            + $"{freshness}{coverage}{limits}{proof.Limitations}";
    }

    private static FindingVerificationProvenance? ReadStoredProvenance(
        ScopeContext scope, FindingVerificationReportRecord report, Finding finding)
    {
        if (finding.Properties is not { } properties
            || !properties.TryGetValue(FindingPropertyKeys.VerificationProvenanceV1, out string? raw)
            || string.IsNullOrWhiteSpace(raw) || raw.Length > 8_192)
        {
            return null;
        }

        try
        {
            var candidate = JsonSerializer.Deserialize<FindingVerificationProvenance>(
                raw, InventoryVerificationProvenanceProjection.JsonOptions);

            if (candidate is null || candidate.SchemaVersion != FindingVerificationProvenance.CurrentSchemaVersion
                || candidate.SubjectKind != VerificationSubjectKind.Finding
                || !string.Equals(candidate.SubjectId, finding.FindingId, StringComparison.Ordinal)
                || candidate.TenantId != scope.TenantId || candidate.WorkspaceId != scope.WorkspaceId
                || candidate.ProjectId != scope.ProjectId || candidate.SourceSnapshotId != report.SourceFindingsSnapshotId
                || candidate.Method is VerificationMethodKind.Unknown or VerificationMethodKind.DeterministicEvidence
                || (candidate.Method == VerificationMethodKind.SelfCheck
                    && candidate.Independence == VerificationIndependenceKind.Independent))
            {
                return null;
            }

            if (candidate.Method is VerificationMethodKind.IndependentModel or VerificationMethodKind.HumanAdjudication)
            {
                // These methods require trusted producer bindings, not just stored evidence IDs.
                return null;
            }

            return candidate;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ResolveStandaloneAssetLabel(Finding? finding, Guid cloudResourceId)
    {
        if (finding?.Properties is { } properties &&
            properties.TryGetValue(SealedInventoryResourceDisplayNamePropertyKey, out string? displayName))
        {
            string trimmed = displayName.Trim();
            if (trimmed.Length > 0 && trimmed.Length <= 128)
                return trimmed;
        }

        return cloudResourceId.ToString("D");
    }

    private static string FormatStandaloneCaptureTime(DateTime capturedUtc) =>
        $"{capturedUtc.ToString("HH:mm", CultureInfo.InvariantCulture)} UTC on "
        + $"{capturedUtc.ToString("MMM", CultureInfo.InvariantCulture)}. {capturedUtc.Day}";

    /// <summary>Optional display name copied onto the sealed finding before export; never resolved from live inventory.</summary>
    internal const string SealedInventoryResourceDisplayNamePropertyKey =
        "architectureIntelligence.sealedInventoryResourceDisplayName";

    private static bool ProvenanceEquals(FindingVerificationProvenance left, FindingVerificationProvenance right) =>
        left == right;

    private static bool Bound(Dictionary<string, string> properties, string key, Guid expected) =>
        expected != Guid.Empty && properties.TryGetValue(key, out string? text) &&
        Guid.TryParse(text, out Guid received) && received == expected;

    private static T? Read<T>(Dictionary<string, string> properties, string key) where T : class
    {
        if (!properties.TryGetValue(key, out string? json) || string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
