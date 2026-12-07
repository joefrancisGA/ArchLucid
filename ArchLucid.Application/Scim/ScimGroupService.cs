using System.Text.Json;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Scim;

public sealed class ScimGroupService(
    IScimGroupRepository groups,
    IAuditService audit,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<ScimGroupService> logger) : IScimGroupService
{
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
    private readonly ILogger<ScimGroupService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private readonly IScimGroupRepository _groups = groups ?? throw new ArgumentNullException(nameof(groups));

    /// <inheritdoc/>
    public Task<(IReadOnlyList<ScimGroupRecord> items, int totalResults)> ListAsync(Guid tenantId, int startIndex, int count,
        CancellationToken cancellationToken)
    {
        return _groups.ListAsync(tenantId, startIndex, Math.Clamp(count, 0, 200), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScimGroupRecord?> GetAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        return _groups.GetByIdAsync(tenantId, id, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<ScimGroupRecord> CreateAsync(Guid tenantId, JsonElement resource, CancellationToken cancellationToken)
    {
        (string displayName, string externalId) = ScimGroupResourceParser.ParseGroup(resource);
        ScimGroupRecord g = await _groups.InsertAsync(tenantId, externalId, displayName, cancellationToken);
        await LogAsync(tenantId, AuditEventTypes.ScimGroupProvisioned,
            $"{{\"groupId\":\"{g.Id:D}\",\"externalId\":\"{JsonSerializer.Serialize(externalId).Trim('"')}\"}}", cancellationToken);
        return g;
    }

    /// <inheritdoc/>
    public async Task ReplaceAsync(Guid tenantId, Guid id, JsonElement resource, CancellationToken cancellationToken)
    {
        _ = await _groups.GetByIdAsync(tenantId, id, cancellationToken) ?? throw new ScimNotFoundException("Group not found.");
        (string displayName, string externalId) = ScimGroupResourceParser.ParseGroup(resource);
        string dataJson = $"{{\"groupId\":\"{id:D}\"}}";

        await CommitRequiredAsync(
            tenantId,
            id,
            AuditEventTypes.ScimGroupMembershipChanged,
            dataJson,
            (unitOfWork, ct) => _groups.ReplaceAsync(
                tenantId,
                id,
                externalId,
                displayName,
                ct,
                unitOfWork?.Connection,
                unitOfWork?.Transaction),
            cancellationToken);
    }

    /// <inheritdoc/>
    public async Task PatchMembersAsync(Guid tenantId, Guid id, JsonElement patch, CancellationToken cancellationToken)
    {
        _ = await _groups.GetByIdAsync(tenantId, id, cancellationToken) ?? throw new ScimNotFoundException("Group not found.");

        if (patch.ValueKind != JsonValueKind.Object || !patch.TryGetProperty("Operations", out JsonElement ops) || ops.ValueKind != JsonValueKind.Array)
            throw new ScimUserResourceParseException("invalidSyntax", "PATCH must include Operations.");

        IReadOnlyList<Guid> initial = await _groups.ListMemberUserIdsAsync(tenantId, id, cancellationToken);
        HashSet<Guid> working = new(initial);
        ScimGroupMemberPatchPlanner.ApplyOrderedOperations(ops, working);
        List<Guid> ordered = working.OrderBy(static u => u).ToList();
        string dataJson = $"{{\"groupId\":\"{id:D}\",\"memberCount\":{ordered.Count}}}";

        await CommitRequiredAsync(
            tenantId,
            id,
            AuditEventTypes.ScimGroupMembershipChanged,
            dataJson,
            (unitOfWork, ct) => _groups.SetMembersAsync(
                tenantId,
                id,
                ordered,
                ct,
                unitOfWork?.Connection,
                unitOfWork?.Transaction),
            cancellationToken);
    }

    private async Task CommitRequiredAsync(
        Guid tenantId,
        Guid groupId,
        string eventType,
        string dataJson,
        Func<IArchLucidUnitOfWork?, CancellationToken, Task> mutateAsync,
        CancellationToken cancellationToken)
    {
        string operationLabel = $"{eventType}:{tenantId:N}:{groupId:N}";
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await mutateAsync(unitOfWork, cancellationToken);
                await LogRequiredAsync(tenantId, eventType, dataJson, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            return;
        }

        try
        {
            await mutateAsync(null, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
            throw;
        }

        // InMemory UoW cannot enlist durable audit; membership is already committed above.
        await LogRequiredAsync(tenantId, eventType, dataJson, unitOfWork: null, cancellationToken);
    }

    private async Task LogAsync(Guid tenantId, string eventType, string dataJson, CancellationToken ct)
    {
        await _audit.LogAsync(new AuditEvent
        {
            EventType = eventType,
            ActorUserId = "scim",
            ActorUserName = "SCIM provisioning",
            TenantId = tenantId,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
            DataJson = dataJson
        }, ct);
    }

    private Task LogRequiredAsync(
        Guid tenantId,
        string eventType,
        string dataJson,
        IArchLucidUnitOfWork? unitOfWork,
        CancellationToken ct)
    {
        AuditEvent auditEvent = new()
        {
            EventType = eventType,
            ActorUserId = "scim",
            ActorUserName = "SCIM provisioning",
            TenantId = tenantId,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
            DataJson = dataJson
        };

        return DurableAuditLogRetry.LogOrThrowAsync(
            token => unitOfWork is null
                ? _audit.LogAsync(auditEvent, token)
                : _audit.LogAsync(auditEvent, unitOfWork, token),
            _logger,
            $"{eventType}:{tenantId:N}",
            ct,
            auditEventTypeForMetrics: eventType);
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "SCIM group {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }
}
