using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Configuration;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;

namespace ArchLucid.Api.Security;

internal sealed record ApprovedRemediationWindow(Guid ApprovalId, DateTimeOffset FromUtc, DateTimeOffset ToUtc);

internal sealed record RemediationRollbackRehearsal(
    string Purpose, int SchemaVersion, Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid InstanceId,
    Guid TargetId, Guid PatternVersionId, Guid EvidenceId, DateTimeOffset IssuedAt, DateTimeOffset TestedAt,
    DateTimeOffset ExpiresAt, string BaselineSha256, string ChangedSha256, string RestoredSha256,
    ApprovedRemediationWindow? ApprovedWindow);

/// <summary>Reads an independently signed disposable rehearsal for one exact frozen action.</summary>
internal sealed class SignedRemediationTimingAdvisoryReader(IConfiguration configuration, TimeProvider clock)
    : IRemediationTimingAdvisoryReader, IEvidenceReader
{
    internal const string Section = "InfraEvidence:RemediationRollbackEvidence";
    internal const string Purpose = "archlucid.infra-evidence.remediation-rollback-rehearsal";
    internal const string FileSuffix = ".rollback-rehearsal.json";
    private static readonly TimeSpan MaximumValidity = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions Wire = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<RemediationTimingAdvisory?> ReadAsync(ProjectScopeKey project, Guid instanceId, Guid targetId,
        Guid patternVersionId, string recommendation, CancellationToken cancellationToken)
    {
        var review = await ReadReviewAsync(new(project, instanceId, targetId, patternVersionId), recommendation,
            clock, this, cancellationToken);
        return new(review.Recommendation, review.Window.ToString(), review.Rollback.ToString(), review.TimingAndRollbackReady);
    }

    async Task<ScopedEvidence?> IEvidenceReader.ReadAsync(ActionScope scope, CancellationToken cancellationToken)
    {
        var project = scope.Project;
        var hasSeparatePlanReviewKey = HasSeparatePlanReviewKey(project);
        if (!hasSeparatePlanReviewKey)
            return null;

        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, FileSuffix,
            project.TenantId, project.WorkspaceId, project.ProjectId, scope.InstanceId, cancellationToken);
        if (verified is null || !hasSeparatePlanReviewKey)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<RemediationRollbackRehearsal>(verified.Payload, Wire);
            if (proof is not { Purpose: Purpose, SchemaVersion: 1 }
                || !project.Matches(proof.TenantId, proof.WorkspaceId, proof.ProjectId)
                || scope.InstanceId != proof.InstanceId || scope.TargetId != proof.TargetId || scope.PatternVersionId != proof.PatternVersionId
                || proof.EvidenceId == Guid.Empty
                || proof.TestedAt.Offset != TimeSpan.Zero || proof.IssuedAt.Offset != TimeSpan.Zero
                || proof.ExpiresAt.Offset != TimeSpan.Zero || proof.TestedAt > proof.IssuedAt
                || proof.IssuedAt > clock.GetUtcNow() || proof.IssuedAt >= proof.ExpiresAt
                || proof.ExpiresAt - proof.TestedAt > MaximumValidity
                || !IsDigest(proof.BaselineSha256) || !IsDigest(proof.ChangedSha256) || !IsDigest(proof.RestoredSha256)
                || string.Equals(proof.BaselineSha256, proof.ChangedSha256, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(proof.BaselineSha256, proof.RestoredSha256, StringComparison.OrdinalIgnoreCase))
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            var approved = proof.ApprovedWindow;
            ApprovedWindow? window = approved is not null && approved.ApprovalId != Guid.Empty
                && approved.FromUtc.Offset == TimeSpan.Zero && approved.ToUtc.Offset == TimeSpan.Zero
                && approved.FromUtc < approved.ToUtc
                ? new(scope, approved.ApprovalId, approved.FromUtc, approved.ToUtc)
                : null;
            // Keep a correctly bound but expired receipt available so the advisory can explain the hold.
            return new(window, new(scope, proof.EvidenceId, proof.TestedAt, proof.ExpiresAt));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool HasSeparatePlanReviewKey(ProjectScopeKey scope)
    {
        string keyPath = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}:PublicKeyBase64";
        string? planReviewKey = configuration.GetSection("InfraEvidence:ReviewedOperationalPlans")[keyPath];
        if (planReviewKey is null)
            return true;

        string? rollbackKey = configuration.GetSection(Section)[keyPath];
        if (planReviewKey is not { Length: > 0 and <= 684 } || rollbackKey is not { Length: > 0 and <= 684 })
            return false;

        try
        {
            return !Convert.FromBase64String(planReviewKey).SequenceEqual(Convert.FromBase64String(rollbackKey));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);
}
