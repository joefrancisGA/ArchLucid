using System.Text.Json;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Normalizes existing evidence receipts without rerunning verification or interpreting model prose.</summary>
internal static class InventoryVerificationProvenanceProjection
{
    internal const int CaptureAgeHours = 24;
    private const string NetworkLimit = "The result concerns only this property at capture time and does not establish network reachability or live state.";
    private const string TlsLimit = "The result concerns only the configured minimum TLS at capture time. Live protocol enforcement was not tested.";
    private const string SharedKeyLimit = "The result concerns only this property at capture time. Live authentication was not tested.";
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    internal static FindingVerificationProvenance? FromProbe(
        ScopeContext scope, VerificationSubjectKind subjectKind, string subjectId, Guid sourceSnapshot,
        Guid inventorySnapshot, InventoryFalsificationProbe probe, DateTime checkedByUtc)
    {
        if (sourceSnapshot == Guid.Empty || inventorySnapshot == Guid.Empty || !HasScope(scope) ||
            !probe.IsValidForScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, inventorySnapshot))
            return null;

        if (probe.Outcome is InventoryFalsificationOutcome.Untestable or InventoryFalsificationOutcome.HumanReviewRequired)
            return new(subjectKind, subjectId, VerificationMethodKind.Unknown, VerificationIndependenceKind.Unknown,
                probe.Outcome == InventoryFalsificationOutcome.Untestable
                    ? VerificationEvidenceOutcome.Untestable : VerificationEvidenceOutcome.HumanReviewRequired,
                null, scope.TenantId, scope.WorkspaceId, scope.ProjectId, sourceSnapshot, null, null, null,
                null, null, null, null, "The scoped evidence did not establish the proposed setting.");

        var outcome = probe.Outcome == InventoryFalsificationOutcome.Refuted
            ? VerificationEvidenceOutcome.Contradicted : VerificationEvidenceOutcome.Supported;

        if (probe.Verification is { CapturedUtc: DateTime captured, Evidence: { } network } observation &&
            network.VerifierVersion == InventoryPublicNetworkAccessVerifier.VerifierVersion &&
            network.MaximumCaptureAgeHours == CaptureAgeHours && WithinCaptureWindow(captured, checkedByUtc) &&
            InventoryPublicNetworkAccessVerifier.IsPublicNetworkAccessProperty(network.PropertyKey))
            return Create(scope, subjectKind, subjectId, sourceSnapshot, inventorySnapshot, observation.CloudResourceId,
                network.ResourceRowId, captured, network.VerifierVersion, "publicNetworkAccess",
                outcome == VerificationEvidenceOutcome.Supported ? "Disabled" : "Enabled", outcome, NetworkLimit);

        if (probe.StorageMinimumTls is { CapturedUtc: DateTime tlsTime, ResourceRowId: Guid tlsRow } tls && WithinCaptureWindow(tlsTime, checkedByUtc))
            return Create(scope, subjectKind, subjectId, sourceSnapshot, inventorySnapshot, tls.CloudResourceId, tlsRow,
                tlsTime, tls.Version, "minimumTlsVersion", tls.ObservedVersion!, outcome, TlsLimit);

        if (probe.StorageSharedKeyAccess is { CapturedUtc: DateTime keyTime, ResourceRowId: Guid keyRow } key && WithinCaptureWindow(keyTime, checkedByUtc))
            return Create(scope, subjectKind, subjectId, sourceSnapshot, inventorySnapshot, key.CloudResourceId, keyRow,
                keyTime, key.VerifierVersion, key.PropertyKey, key.ObservedEnabled == true ? "true" : "false", outcome, SharedKeyLimit);

        return null;
    }

    internal static FindingVerificationProvenance? FromAgentReceipt(
        ScopeContext scope, string findingId, Guid runId, Guid sourceSnapshot, AgentInventoryFindingReceipt receipt, DateTime checkedByUtc)
    {
        if (receipt.RunId != runId || receipt.TenantId != scope.TenantId ||
            receipt.WorkspaceId != scope.WorkspaceId || receipt.ProjectId != scope.ProjectId ||
            !WithinCaptureWindow(receipt.CapturedUtc, checkedByUtc))
            return null;

        var (property, value, limits) = receipt.Claim.Kind switch
        {
            AgentInventoryClaimKind.PublicNetworkAccessDisabled => ("publicNetworkAccess", "Disabled", NetworkLimit),
            AgentInventoryClaimKind.StorageMinimumTls12 => ("minimumTlsVersion", "1.2", TlsLimit),
            AgentInventoryClaimKind.StorageSharedKeyAccessDisabled => ("allowSharedKeyAccess", "false", SharedKeyLimit),
            _ => (string.Empty, string.Empty, string.Empty),
        };
        return property.Length == 0 ? null : Create(scope, VerificationSubjectKind.Finding, findingId,
            sourceSnapshot, receipt.SnapshotId, receipt.Claim.CloudResourceId, receipt.ResourceRowId, receipt.CapturedUtc,
            receipt.Version, property, value, VerificationEvidenceOutcome.Supported, limits);
    }

    private static FindingVerificationProvenance? Create(
        ScopeContext scope, VerificationSubjectKind subjectKind, string subjectId, Guid sourceSnapshot,
        Guid inventorySnapshot, Guid resource, Guid row, DateTime captured, string version, string property,
        string observed, VerificationEvidenceOutcome outcome, string limits) =>
        HasScope(scope) && sourceSnapshot != Guid.Empty && inventorySnapshot != Guid.Empty && resource != Guid.Empty &&
        row != Guid.Empty && captured.Kind == DateTimeKind.Utc && captured != default
            ? new(subjectKind, subjectId, VerificationMethodKind.DeterministicEvidence, VerificationIndependenceKind.Independent,
                outcome, version, scope.TenantId, scope.WorkspaceId, scope.ProjectId, sourceSnapshot, inventorySnapshot,
                resource, row, captured, CaptureAgeHours, property, observed, limits)
            : null;

    internal static bool WithinCaptureWindow(DateTime capturedUtc, DateTime checkedByUtc) =>
        capturedUtc != default && (checkedByUtc == default ||
            (capturedUtc <= checkedByUtc && checkedByUtc - capturedUtc <= TimeSpan.FromHours(CaptureAgeHours)));

    private static bool HasScope(ScopeContext scope) =>
        scope.TenantId != Guid.Empty && scope.WorkspaceId != Guid.Empty && scope.ProjectId != Guid.Empty;
}
