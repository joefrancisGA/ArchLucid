using ArchLucid.Application.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance.Stickiness;

public sealed partial class GovernanceStickinessFacade
{
    /// <inheritdoc />
    public async Task<RiskExceptionRecord> CreateRiskExceptionAsync(
        CreateRiskExceptionRequest request,
        CancellationToken ct)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        FindingInspectResponse finding = await RequireFindingInspectInScopeAsync(scope, request.FindingId.Trim(), ct);
        EnsureRunMatchesFindingAuthorityRun(request.RunId, finding);
        await EnsureRunInScopeWhenProvidedAsync(scope, request.RunId, ct);
        await EnsureManifestMatchesRunWhenProvidedAsync(scope, request.RunId, request.ManifestId, ct);

        CreateRiskExceptionRequest normalized = new()
        {
            FindingId = finding.FindingId,
            RunId = request.RunId,
            ManifestId = request.ManifestId,
            OwnerUserId = request.OwnerUserId,
            Rationale = request.Rationale,
            EvidenceRef = request.EvidenceRef,
            ExpiresAtUtc = request.ExpiresAtUtc,
        };

        Guid runIdForGuard = normalized.RunId ?? finding.RunId;

        if (runIdForGuard != Guid.Empty)
        {
            await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
                runIdForGuard,
                scope,
                _authorityQueryService,
                _manifestHashService,
                ct);
        }

        return await _riskExceptionService.CreateAsync(
            normalized,
            scope,
            _actorContext.GetActorId(),
            ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RiskExceptionRecord>> ListRiskExceptionsAsync(
        Guid? projectId,
        CancellationToken ct)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        if (!GovernanceQueryProjectScope.TryResolve(projectId, scope, out Guid resolvedProjectId))
            return [];

        await EnsureRegistersSealedManifestOrThrowAsync(resolvedProjectId, ct).ConfigureAwait(false);

        IReadOnlyList<RiskExceptionRecord> records =
            await _riskExceptionService.ListActiveAsync(scope.TenantId, resolvedProjectId, ct)
            ?? Array.Empty<RiskExceptionRecord>();

        return RiskExceptionScope.FilterActiveToScope(records, scope);
    }

    /// <inheritdoc />
    public async Task RevokeRiskExceptionAsync(Guid riskExceptionId, CancellationToken ct)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        await EnsureRiskExceptionInScopeAsync(scope, riskExceptionId, ct);

        RiskExceptionRecord? existing = await _riskExceptionService.GetByIdAsync(scope.TenantId, riskExceptionId, ct);

        if (existing?.RunId is { } revokeRunId && revokeRunId != Guid.Empty)
        {
            await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
                revokeRunId,
                scope,
                _authorityQueryService,
                _manifestHashService,
                ct);
        }

        await _riskExceptionService.RevokeAsync(
            scope.TenantId,
            riskExceptionId,
            _actorContext.GetActorId(),
            ct);
    }

    /// <inheritdoc />
    public async Task<RiskExceptionRecord> RenewRiskExceptionAsync(
        Guid riskExceptionId,
        RenewRiskExceptionRequest request,
        CancellationToken ct)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        await EnsureRiskExceptionInScopeAsync(scope, riskExceptionId, ct);

        RiskExceptionRecord? existing = await _riskExceptionService.GetByIdAsync(scope.TenantId, riskExceptionId, ct);

        if (existing?.RunId is { } renewRunId && renewRunId != Guid.Empty)
        {
            await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
                renewRunId,
                scope,
                _authorityQueryService,
                _manifestHashService,
                ct);
        }

        return await _riskExceptionService.RenewAsync(
            scope.TenantId,
            riskExceptionId,
            request,
            _actorContext.GetActorId(),
            ct);
    }

    /// <inheritdoc />
    public async Task<RiskExceptionConditionalApprovalHistoryView> GetRiskExceptionConditionalApprovalHistoryAsync(
        Guid riskExceptionId,
        CancellationToken ct)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        await EnsureRiskExceptionInScopeAsync(scope, riskExceptionId, ct);

        RiskExceptionRecord? existing = await _riskExceptionService.GetByIdAsync(scope.TenantId, riskExceptionId, ct);

        if (existing?.RunId is { } runId && runId != Guid.Empty)
        {
            await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
                runId,
                scope,
                _authorityQueryService,
                _manifestHashService,
                ct);
        }

        return await _riskExceptionService.GetConditionalApprovalHistoryAsync(scope.TenantId, riskExceptionId, ct);
    }

    /// <inheritdoc />
    public async Task<RiskExceptionConditionalApprovalHistoryView> RecordRiskExceptionConditionalApprovalAsync(
        Guid riskExceptionId,
        RecordRiskExceptionConditionalApprovalRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        await EnsureRiskExceptionInScopeAsync(scope, riskExceptionId, ct);

        RiskExceptionRecord? existing = await _riskExceptionService.GetByIdAsync(scope.TenantId, riskExceptionId, ct);

        if (existing?.RunId is { } runId && runId != Guid.Empty)
        {
            await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
                runId,
                scope,
                _authorityQueryService,
                _manifestHashService,
                ct);
        }

        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);

        return await _conditionalApprovalRecordingService.RecordAsync(
            projectScope,
            riskExceptionId,
            request,
            _actorContext.GetActorId(),
            ct);
    }

    private async Task EnsureRiskExceptionInScopeAsync(ScopeContext scope, Guid riskExceptionId, CancellationToken ct)
    {
        RiskExceptionRecord? record = await _riskExceptionService.GetByIdAsync(scope.TenantId, riskExceptionId, ct);

        if (!RiskExceptionScope.IsVisibleInScope(record, scope))
            throw new InvalidOperationException("Risk exception was not found.");
    }
}
