using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Tenancy;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.OperationalDependencies;

public enum OperationalSafetySettingsWriteStatus { Saved, Invalid, Outdated, DurableSettingsUnavailable }

public sealed record OperationalSafetySettingsView(
    string ExpectedRevision, OperationalSafetyPolicy? Override, PinnedOperationalSafetyPolicy Effective);
public sealed record OperationalSafetySettingsWriteResult(
    OperationalSafetySettingsWriteStatus Status, string? Revision, IReadOnlyList<string> Errors);

/// <summary>Reads only the current caller scope and writes one revision with its durable governance audit.</summary>
public sealed class OperationalSafetyPolicySettings(
    ITenantSettingsRepository repository,
    IScopeContextProvider scopes,
    IArchLucidUnitOfWorkFactory unitsOfWork,
    IAuditService audit,
    ILogger<OperationalSafetyPolicySettings> logger)
{
    private const string ProjectDefaultContext = "project-default";
    private const string NoRevision = "none";

    public async Task<OperationalSafetySettingsView> ReadAsync(string? serviceId, CancellationToken ct)
    {
        OperationalDependencyScope scope = CurrentScope();
        ValidateServiceId(serviceId);
        var rows = await ReadLayersAsync(scope, serviceId, ct);
        return ProjectView(scope, serviceId, rows);
    }

    public async Task<PinnedOperationalSafetyPolicy> PinAsync(OperationalContinuityContext context, CancellationToken ct)
    {
        OperationalDependencyScope scope = CurrentScope();
        if (context.Scope != scope)
            throw new InvalidOperationException("The continuity context must match the authorized project scope.");

        ValidateServiceId(context.ServiceId);
        var rows = await ReadLayersAsync(scope, context.ServiceId, ct);
        return ProjectView(scope, context.ServiceId, rows).Effective;
    }

    // AdminAuthority is required by the HTTP boundary. No tenant, actor role, or scope is accepted from the body.
    public async Task<OperationalSafetySettingsWriteResult> ReplaceAsync(
        string? serviceId, string? expectedRevision, OperationalSafetyPolicy? policy, string actorId, CancellationToken ct)
    {
        OperationalDependencyScope scope = CurrentScope();
        if (serviceId is not null && !OperationalSafetyPolicyRules.IsValidServiceId(serviceId))
            return Invalid(["invalid-service-id"]);
        if (string.IsNullOrWhiteSpace(expectedRevision) || expectedRevision.Length > 80)
            return Invalid(["expected-revision-required"]);
        if (policy is null || string.IsNullOrWhiteSpace(actorId) || actorId == "unknown")
            return Invalid(["policy-and-authenticated-actor-required"]);

        var errors = OperationalSafetyPolicyRules.Validate(policy);
        if (errors.Count > 0)
            return Invalid(errors);

        var rows = await ReadLayersAsync(scope, serviceId, ct);
        string? current = serviceId is null ? rows.Project : rows.Service;
        if (!string.Equals(expectedRevision, RevisionOf(current), StringComparison.Ordinal))
            return new(OperationalSafetySettingsWriteStatus.Outdated, null, ["effective-settings-revision-changed"]);

        var next = new VersionedOperationalSafetyPolicy(Guid.NewGuid(), policy);
        string value;
        try
        {
            value = OperationalSafetyPolicyCodec.Encode(next);
        }
        catch (ArgumentException)
        {
            return Invalid(["policy-exceeds-bounded-storage"]);
        }

        await using var work = await unitsOfWork.CreateAsync(ct);
        if (!work.SupportsExternalTransaction)
            return new(OperationalSafetySettingsWriteStatus.DurableSettingsUnavailable, null, ["transactional-settings-not-configured"]);

        string key = SettingKey(scope, serviceId);
        if (!await repository.TryReplaceOperationalSafetySettingAsync(scope.TenantId, key, current, value, work, ct))
            return new(OperationalSafetySettingsWriteStatus.Outdated, null, ["effective-settings-revision-changed"]);

        var evt = new AuditEvent
        {
            EventType = AuditEventTypes.OperationalSafetyPolicyUpdated,
            ExplicitActor = true,
            ActorUserId = actorId,
            ActorUserName = actorId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DataJson = JsonSerializer.Serialize(new { settingKey = key, replacedRevision = expectedRevision, revision = next.Revision, policy }),
        };
        // One append attempt inside this SQL transaction. Do not retry on a potentially aborted transaction.
        await DurableAuditLogRetry.LogOrThrowAsync(c => audit.LogAsync(evt, work, c), logger,
            "operational-safety-policy-update", ct, maxAttempts: 1, auditEventTypeForMetrics: evt.EventType);
        await work.CommitAsync(ct);

        return new(OperationalSafetySettingsWriteStatus.Saved, next.Revision.ToString("N"), []);
    }

    private static OperationalSafetySettingsView ProjectView(OperationalDependencyScope scope, string? serviceId,
        TenantOperationalSafetySettingValues rows)
    {
        var project = OperationalSafetyPolicyCodec.Decode(rows.Project);
        var exact = OperationalSafetyPolicyCodec.Decode(rows.Service);
        bool invalid = (rows.Project is not null && project is null) || (rows.Service is not null && exact is null);
        var effective = OperationalSafetyPolicyRules.Resolve(scope, serviceId ?? ProjectDefaultContext, project, exact,
            invalid ? "stored-policy-cannot-be-validated" : null);
        return new(RevisionOf(serviceId is null ? rows.Project : rows.Service), serviceId is null ? project?.Policy : exact?.Policy, effective);
    }

    private Task<TenantOperationalSafetySettingValues> ReadLayersAsync(OperationalDependencyScope scope, string? serviceId, CancellationToken ct) =>
        repository.ReadOperationalSafetySettingsAsync(scope.TenantId, SettingKey(scope, null),
            serviceId is null ? null : SettingKey(scope, serviceId), ct);

    private OperationalDependencyScope CurrentScope()
    {
        ScopeContext scope = scopes.GetCurrentScope();
        var resolved = new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        return resolved.IsComplete ? resolved : throw new InvalidOperationException("An authorized tenant, workspace and project are required.");
    }

    private static void ValidateServiceId(string? serviceId)
    {
        if (serviceId is not null && !OperationalSafetyPolicyRules.IsValidServiceId(serviceId))
            throw new ArgumentException("An exact nonempty service ID is required.", nameof(serviceId));
    }

    private static string SettingKey(OperationalDependencyScope scope, string? serviceId) =>
        TenantSettingKeys.OperationalSafetyPolicyPrefix + Digest($"{scope.WorkspaceId:N}/{scope.ProjectId:N}/"
            + (serviceId is null ? "project" : "service:" + serviceId));

    private static string RevisionOf(string? raw) => raw is null ? NoRevision
        : OperationalSafetyPolicyCodec.Decode(raw)?.Revision.ToString("N") ?? "invalid:" + Digest(raw);

    private static string Digest(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static OperationalSafetySettingsWriteResult Invalid(IReadOnlyList<string> errors) =>
        new(OperationalSafetySettingsWriteStatus.Invalid, null, errors);
}
