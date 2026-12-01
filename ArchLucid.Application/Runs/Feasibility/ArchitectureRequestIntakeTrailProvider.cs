using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Decisioning;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Runs.Feasibility;

/// <inheritdoc cref="IDecisionIntakeTrailProvider" />
public sealed class ArchitectureRequestIntakeTrailProvider(
    IScopeContextProvider scopeContextProvider,
    IRunRepository runRepository,
    IArchitectureRequestRepository architectureRequestRepository) : IDecisionIntakeTrailProvider
{
    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IArchitectureRequestRepository _architectureRequestRepository =
        architectureRequestRepository ?? throw new ArgumentNullException(nameof(architectureRequestRepository));

    /// <inheritdoc />
    public async Task<TransparencyTrail?> TryGetTransparencyTrailAsync(Guid runId, CancellationToken cancellationToken)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunRecord? run = await _runRepository.GetByIdAsync(scope, runId, cancellationToken);

        if (run is null)
            return null;

        DecisionIntakeRunHeader header = ToHeader(run);
        return await TryGetTransparencyTrailForLoadedRunAsync(scope, header, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TransparencyTrail?> TryGetTransparencyTrailForLoadedRunAsync(
        ScopeContext scope, DecisionIntakeRunHeader run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(run);

        if (scope.TenantId == Guid.Empty || run.TenantId != scope.TenantId ||
            run.WorkspaceId != scope.WorkspaceId || run.ScopeProjectId != scope.ProjectId ||
            run.ArchivedUtc.HasValue || string.IsNullOrWhiteSpace(run.ArchitectureRequestId))
            return null;

        ArchitectureRequest? request =
            await _architectureRequestRepository.GetByIdAsync(run.ArchitectureRequestId, cancellationToken);

        if (request is null)
            return null;

        if (!string.Equals(request.RequestSource, "draft-intake", StringComparison.OrdinalIgnoreCase))
            return null;

        return request.IntakeTransparencyTrail;
    }

    internal static DecisionIntakeRunHeader ToHeader(RunRecord run) =>
        new(run.TenantId, run.WorkspaceId, run.ScopeProjectId, run.ArchivedUtc, run.ArchitectureRequestId);
}
