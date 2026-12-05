using ArchLucid.Application.Operations;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Marks <c>dbo.Runs</c> terminal when deferred authority pipeline work dead-letters.
/// </summary>
public static class AuthorityPipelineDeadLetterRunMarker
{
    /// <summary>
    ///     Persists <see cref="ArchitectureRunStatus.Failed" /> with a schema-versioned failure summary when the run row exists.
    /// </summary>
    public static async Task TryMarkRunDeadLetteredAsync(
        IRunRepository runRepository,
        ScopeContext scope,
        Guid runId,
        string deadLetterSummary,
        DateTime completedUtc,
        CancellationToken cancellationToken,
        IAuthorityPipelineWorkRepository? authorityWork = null)
    {
        ArgumentNullException.ThrowIfNull(runRepository);
        ArgumentNullException.ThrowIfNull(scope);

        RunRecord? run = await AuthorityPipelineWorkHandlerCore
            .FindBoundActiveRunAsync(runRepository, scope, runId, cancellationToken).ConfigureAwait(false);

        if (run is null || OperationRunCancellationMarker.IsAlreadyCanceled(run))
            return;

        if (string.Equals(run.LegacyRunStatus, nameof(ArchitectureRunStatus.Committed), StringComparison.OrdinalIgnoreCase))
            return;

        if (authorityWork is not null && run.RetryCount > 0 &&
            await authorityWork.HasBoundManualRetryOperationAsync(ProjectScopeKey.From(scope), runId, run.RetryCount, cancellationToken))
            return; // A legacy delivery lost ownership. The run row version also fences a concurrent reopen.

        run.LegacyRunStatus = nameof(ArchitectureRunStatus.Failed);
        run.CompletedUtc = completedUtc;
        run.LastFailureReason = BuildFailureReasonJson(deadLetterSummary);
        await runRepository.UpdateAsync(run, cancellationToken).ConfigureAwait(false);
    }

    public static string BuildFailureReasonJson(string deadLetterSummary)
    {
        AgentExecutionFailureSummary summary = new()
        {
            FailureClass = AgentExecutionFailureClasses.PipelineDeadLetter,
            ReasonCode = "authorityPipelineWorkDeadLettered",
        };

        return AgentExecutionFailureSummaryJson.Serialize(summary);
    }
}
