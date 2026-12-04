using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Alerts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Configuration;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowCohort;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Api.Security;

/// <summary>Authenticates separate short-lived authority and evidence envelopes for one scoped alert.</summary>
internal sealed class SignedMaintenanceShadowEvidenceReader(IConfiguration configuration, TimeProvider clock)
    : IMaintenanceShadowEvidenceReader
{
    internal const string ApprovalSection = "InfraEvidence:MaintenanceShadowApprovals";
    internal const string DeploymentSection = "InfraEvidence:MaintenanceShadowDeploymentEvidence";
    internal const string ApprovalPurpose = "archlucid.alerts.maintenance-shadow-approval";
    internal const string DeploymentPurpose = "archlucid.alerts.maintenance-shadow-deployment";
    internal const string ApprovalSuffix = ".maintenance-approval.json";
    internal const string DeploymentSuffix = ".maintenance-deployment.json";
    private static readonly TimeSpan ApprovalLease = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan EvidenceLease = TimeSpan.FromHours(1);
    private static readonly JsonSerializerOptions Wire = new()
    {
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal sealed record Binding(Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid AlertId,
        string ServiceId, Guid ResourceId, Guid ChangeId, Guid Revision);
    internal sealed record ApprovalRow(Guid ChangeId, Guid Revision, Guid ReceiptId, Guid ApproverId, Guid DeploymentId,
        string PolicyPin, DateTimeOffset ApprovedUtc, DateTimeOffset StartsUtc, DateTimeOffset EndsUtc,
        bool AllowsCoalescing, bool Revoked);
    internal sealed record ApprovalEnvelope(string Purpose, int SchemaVersion, Binding Binding, DateTimeOffset IssuedUtc,
        DateTimeOffset ExpiresUtc, FindingSeverity Severity, bool? Mandatory, bool Complete, ApprovalRow[] Approvals);
    internal sealed record DeploymentEnvelope(string Purpose, int SchemaVersion, Binding Binding, Guid ApprovalReceiptId,
        Guid DeploymentId, Guid EvidenceId, DateTimeOffset IssuedUtc, DateTimeOffset ObservedUtc,
        DateTimeOffset ValidUntilUtc, MaintenanceCondition Condition);

    public async Task<Source?> ReadAsync(Target target, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!Valid(target))
            return null;
        var authority = CaptureAuthority(target.Scope);
        if (!DistinctKeys(authority.Approval.PublicKey, authority.Deployment.PublicKey))
            return null;
        var approvalBytes = await ReadAsync(target, ApprovalSection, ApprovalSuffix, ct);
        if (approvalBytes is null)
            return null;
        try
        {
            var approval = JsonSerializer.Deserialize<ApprovalEnvelope>(approvalBytes.Payload, Wire);
            var now = clock.GetUtcNow();
            if (approval is not { Purpose: ApprovalPurpose, SchemaVersion: 1, Complete: true, Mandatory: bool mandatory }
                || !Matches(approval.Binding, target) || !ValidLease(approval.IssuedUtc, approval.ExpiresUtc, now, ApprovalLease)
                || !Enum.IsDefined(approval.Severity) || approval.Approvals is not { Length: <= MaxApprovals }
                || approval.Approvals.Any(row => row is null) || CaptureAuthority(target.Scope) != authority)
                return null;

            var scoped = approval.Approvals.Select(row => new Approval(target.Scope, target.Service, target.Resource,
                row.ChangeId, row.Revision, row.ReceiptId, row.ApproverId, row.DeploymentId, row.PolicyPin,
                row.ApprovedUtc, row.StartsUtc, row.EndsUtc, row.AllowsCoalescing, row.Revoked)).ToArray();
            var exact = scoped.Where(row => row.Change == target.Change && row.Revision == target.Revision).Take(2).ToArray();
            DeploymentEvidence? observed = null;
            if (exact is [{ Revoked: false } selected])
            {
                var bytes = await ReadAsync(target, DeploymentSection, DeploymentSuffix, ct);
                now = clock.GetUtcNow();
                if (bytes is not null)
                {
                    var deployment = TryDeployment(bytes.Payload);
                    if (deployment is { Purpose: DeploymentPurpose, SchemaVersion: 1 } && Matches(deployment.Binding, target)
                        && deployment.ApprovalReceiptId == selected.ApprovalReceipt && deployment.DeploymentId == selected.Deployment
                        && deployment.EvidenceId != Guid.Empty && Enum.IsDefined(deployment.Condition)
                        && Utc(deployment.ObservedUtc) && deployment.ObservedUtc <= deployment.IssuedUtc
                        && ValidLease(deployment.IssuedUtc, deployment.ValidUntilUtc, now, EvidenceLease))
                    {
                        observed = new(target.Scope, target.Resource, target.Change, target.Revision, selected.ApprovalReceipt,
                            selected.Deployment, deployment.EvidenceId, deployment.ObservedUtc, deployment.ValidUntilUtc, deployment.Condition);
                    }
                }
            }

            ct.ThrowIfCancellationRequested();
            return CaptureAuthority(target.Scope) == authority && clock.GetUtcNow() < approval.ExpiresUtc
                ? new(approval.Severity, mandatory, scoped, true, observed) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private Task<SignedOperationalScopeSpool.Authenticated?> ReadAsync(Target target, string section, string suffix, CancellationToken ct) =>
        SignedOperationalScopeSpool.ReadAsync(configuration, section, suffix,
            target.Scope.TenantId, target.Scope.WorkspaceId, target.Scope.ProjectId, target.Alert, ct);

    private sealed record Trust(string? FeatureEnabled, string? ProjectEnabled, string? Root, string? KeyId, string? PublicKey);

    private (Trust Approval, Trust Deployment) CaptureAuthority(ProjectScopeKey scope)
    {
        string key = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
        return (Capture(ApprovalSection), Capture(DeploymentSection));

        Trust Capture(string section)
        {
            var feature = configuration.GetSection(section);
            var project = feature.GetSection(key);
            return new(feature["Enabled"], project["Enabled"], feature["SpoolRoot"], project["KeyId"], project["PublicKeyBase64"]);
        }
    }

    private static bool DistinctKeys(string? approval, string? deployment)
    {
        if (approval is not { Length: > 0 and <= 684 } || deployment is not { Length: > 0 and <= 684 })
            return false;
        try
        {
            using var approvalVerifier = System.Security.Cryptography.ECDsa.Create();
            using var deploymentVerifier = System.Security.Cryptography.ECDsa.Create();
            var a = Convert.FromBase64String(approval);
            var b = Convert.FromBase64String(deployment);
            approvalVerifier.ImportSubjectPublicKeyInfo(a, out int aRead);
            deploymentVerifier.ImportSubjectPublicKeyInfo(b, out int bRead);
            if (aRead != a.Length || bRead != b.Length)
                return false;
            var approvalPoint = approvalVerifier.ExportParameters(false).Q;
            var deploymentPoint = deploymentVerifier.ExportParameters(false).Q;
            return !approvalPoint.X.AsSpan().SequenceEqual(deploymentPoint.X) ||
                !approvalPoint.Y.AsSpan().SequenceEqual(deploymentPoint.Y);
        }
        catch (Exception e) when (e is FormatException or System.Security.Cryptography.CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private static DeploymentEnvelope? TryDeployment(byte[] payload)
    {
        try { return JsonSerializer.Deserialize<DeploymentEnvelope>(payload, Wire); }
        catch (JsonException) { return null; }
    }

    private static bool Matches(Binding? b, Target t) => b is not null && t.Scope.Matches(b.TenantId, b.WorkspaceId, b.ProjectId)
        && b.AlertId == t.Alert && b.ServiceId == t.Service && b.ResourceId == t.Resource && b.ChangeId == t.Change && b.Revision == t.Revision;

    private static bool ValidLease(DateTimeOffset issued, DateTimeOffset expires, DateTimeOffset now, TimeSpan bound) =>
        Utc(issued) && Utc(expires) && issued <= now && now < expires && expires - issued <= bound;
}
