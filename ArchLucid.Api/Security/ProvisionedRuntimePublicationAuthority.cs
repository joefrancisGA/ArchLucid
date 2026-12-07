using System.Security.Claims;

using ArchLucid.Application.InfraEvidence.SecureNowArchitect;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Api.Security;

/// <summary>Publication requires an independently authenticated worker and an explicit
/// administrator-provisioned grant for the exact runtime scope. Read grants are not
/// sufficient. The default trusted-worker identity provider denies all requests.</summary>
internal sealed class ProvisionedRuntimePublicationAuthority(
    IConfiguration config,
    ITrustedWorkerIdentity identities,
    ICentralAuthorizationDecisions decisions,
    ICentralAuthorizationAudit audit,
    TimeProvider clock,
    ILogger<ProvisionedRuntimePublicationAuthority> logger)
    : IRuntimeAttestationPublicationAuthority
{
    public const string PublishAction = "runtime.telemetry.publish";
    public const string WorkerCallerKind = WorkerAuthorizationAdapter.WorkerCallerKind;

    public async Task<bool> CanPublishAsync(RuntimeObservationRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Guid configuredEvidenceRunId = TryConfiguredEvidenceRunId(request);

        try
        {
            if (request.TenantId == Guid.Empty || request.WorkspaceId == Guid.Empty ||
                request.ProjectId == Guid.Empty || string.IsNullOrWhiteSpace(request.ResourceId) ||
                string.IsNullOrWhiteSpace(request.DeploymentGeneration) ||
                string.IsNullOrWhiteSpace(request.RuntimeFamily))
                return await DenyPublishAsync(request, Guid.Empty, "publication_request_invalid", ct);

            ClaimsPrincipal? principal = await identities.ResolveAsync(ct);

            if (principal?.Identity?.IsAuthenticated != true)
                return await DenyPublishAsync(request, configuredEvidenceRunId, "worker_identity_unavailable", ct);

            if (principal.Identity is not ClaimsIdentity identity)
                return await DenyPublishAsync(request, configuredEvidenceRunId, "publication_subject_invalid", ct);

            Claim[] subjects = identity.FindAll(ClaimTypes.NameIdentifier).ToArray();

            if (subjects.Length != 1 || string.IsNullOrWhiteSpace(subjects[0].Value) ||
                string.IsNullOrWhiteSpace(subjects[0].Issuer))
                return await DenyPublishAsync(request, configuredEvidenceRunId, "publication_subject_invalid", ct);

            bool Grant(out Guid runId)
            {
                IConfigurationSection provision = RuntimeTelemetryProvisioning.Scope(config, request);
                runId = Guid.Empty;
                return RuntimeTelemetryProvisioning.Enabled(config) &&
                    bool.TryParse(provision["Publication:Enabled"], out bool enabled) && enabled &&
                    string.Equals(provision["Publication:Subject"], subjects[0].Value, StringComparison.Ordinal) &&
                    string.Equals(provision["Publication:Issuer"], subjects[0].Issuer, StringComparison.Ordinal) &&
                    Guid.TryParse(provision["EvidenceRunId"], out runId) && runId != Guid.Empty;
            }

            if (!Grant(out Guid run))
                return await DenyPublishAsync(request, configuredEvidenceRunId, "publication_grant_missing", ct);

            // Existing central gate establishes current server-side run entitlement and audit.
            // The separate publication grant is mandatory in addition to that read decision.
            CentralAuthorizationDecision decision = await decisions.DecideAsync(principal,
                new("evidence.read", request.TenantId, request.WorkspaceId, request.ProjectId, run), ct);

            if (!decision.Allowed)
                return false;

            // Re-check grant immediately before journaling publish allow (TOCTOU).
            if (!Grant(out Guid current) || current != run)
                return await DenyPublishAsync(request, run, "publication_grant_revoked_or_mismatch", ct);

            await audit.WriteAsync(
                new CentralAuthorizationAuditRecord(
                    Guid.NewGuid(),
                    PublishAction,
                    request.TenantId,
                    request.WorkspaceId,
                    request.ProjectId,
                    run,
                    Allowed: true,
                    "explicit_scoped_producer_grant",
                    WorkerCallerKind,
                    clock.GetUtcNow()),
                ct);

            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Unexpected faults must still journal a publish deny for forensic analysis (fail-closed).
            logger.LogWarning(
                ex,
                "Runtime publication authority fault for tenant {TenantId}; journaling deny.",
                request.TenantId);
            return await DenyPublishAsync(request, configuredEvidenceRunId, "publication_authority_fault", ct);
        }
    }

    private Guid TryConfiguredEvidenceRunId(RuntimeObservationRequest request)
    {
        try
        {
            IConfigurationSection provision = RuntimeTelemetryProvisioning.Scope(config, request);

            return Guid.TryParse(provision["EvidenceRunId"], out Guid runId) && runId != Guid.Empty
                ? runId
                : Guid.Empty;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Deny journaling must still run when scope-key provisioning cannot be read.
            logger.LogWarning(ex, "Could not read configured evidence run id for a publication deny journal.");

            return Guid.Empty;
        }
    }

    private async Task<bool> DenyPublishAsync(
        RuntimeObservationRequest request,
        Guid resourceId,
        string reason,
        CancellationToken ct)
    {
        try
        {
            await audit.WriteAsync(
                new CentralAuthorizationAuditRecord(
                    Guid.NewGuid(),
                    PublishAction,
                    request.TenantId,
                    request.WorkspaceId,
                    request.ProjectId,
                    resourceId,
                    Allowed: false,
                    reason,
                    WorkerCallerKind,
                    clock.GetUtcNow()),
                ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Fail closed; deny audit failure must not become an allow.
            logger.LogWarning(
                ex,
                "Failed to journal runtime publication deny ({Reason}) for tenant {TenantId}.",
                reason,
                request.TenantId);
        }

        return false;
    }
}
