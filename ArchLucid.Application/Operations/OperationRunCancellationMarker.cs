using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

using ArchLucid.Application.Runs;

namespace ArchLucid.Application.Operations;

/// <summary>Persists cooperative cancel as a terminal run failure with <c>failureClass=canceled</c> (TB-2076).</summary>
public sealed class OperationRunCancellationMarker(IRunRepository runRepository,
    IAuthorityPipelineWorkRepository? authorityWork = null)
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    internal async Task<AuthorityManualRetryCancellation> TryCancelManualAuthorityRetryAsync(
        ScopeContext scope, Guid runId, CancellationToken ct)
    {
        if (authorityWork is null || scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return AuthorityManualRetryCancellation.NotOwned;

        AuthorityManualRetryCancellation outcome = await authorityWork.TryCancelManualRetryAsync(
            ProjectScopeKey.From(scope), runId, CanceledReason(), TimeProvider.System.UtcNowDateTime(), ct);
        if (outcome != AuthorityManualRetryCancellation.NotOwned)
            await _runRepository.EvictCachedRunAsync(scope, runId, CancellationToken.None);
        return outcome;
    }

    public async Task<bool> TryMarkRunCanceledAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        RunRecord? header = await _runRepository.GetByIdAsync(scope, runId, cancellationToken);

        if (header is null)
            return false;

        if (string.Equals(
                header.LegacyRunStatus,
                nameof(ArchitectureRunStatus.Committed),
                StringComparison.OrdinalIgnoreCase))
            return false;

        if (IsAlreadyCanceled(header))
            return true;

        header.LegacyRunStatus = ArchitectureRunStatus.Failed.ToString();
        header.CompletedUtc = TimeProvider.System.UtcNowDateTime();
        header.LastFailureReason = CanceledReason();

        await _runRepository.UpdateAsync(header, cancellationToken);

        return true;
    }

    private static string CanceledReason() => AgentExecutionFailureSummaryJson.Serialize(
        new AgentExecutionFailureSummary { FailureClass = AgentExecutionFailureClasses.Canceled, ReasonCode = "user_requested" });

    internal static bool IsAlreadyCanceled(RunRecord run) =>
        AgentExecutionFailureSummaryJson.TryDeserialize(run.LastFailureReason)?.FailureClass
        == AgentExecutionFailureClasses.Canceled;
}
