using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed class AuthorityClosedLoopStrengtheningPass(
    IClosedLoopArchitectureReasoningOrchestrator closedLoopOrchestrator,
    IArchitectureIntelligenceProductRunSourceContextLoader sourceContextLoader,
    IClosedLoopManifestMerger manifestMerger,
    IArchitectureIntelligenceProductPublishService productPublishService,
    IArchitectureRequestRepository? architectureRequestRepository,
    IOptionsMonitor<ArchitectureIntelligencePipelineOptions> options,
    ILogger<AuthorityClosedLoopStrengtheningPass> logger) : IAuthorityClosedLoopStrengtheningPass
{
    public async Task TryStrengthenManifestAsync(
        ScopeContext scope,
        RunRecord run,
        ContextIngestionRequest request,
        ManifestDocument manifest,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(manifest);

        if (!options.CurrentValue.StrengthenDefaultPackage && !options.CurrentValue.StrengthenAllReviewPackages)
            return;

        if (!options.CurrentValue.StrengthenAllReviewPackages && !IsGoldenCohortSystem(request.ProjectId))
            return;

        try
        {
            // Existing linked runs retain the version-pin and identity updates of the standalone save path.
            bool useOwnedHeader = unitOfWork is not null && run.ArchitectureId is null && run.GoldenManifestId is null;
            ClosedLoopReasoningRequest closedLoopRequest =
                await BuildClosedLoopRequestAsync(scope, run, request, useOwnedHeader, cancellationToken);

            ClosedLoopReasoningResult result = useOwnedHeader
                ? await closedLoopOrchestrator.RunForNewAuthorityRunAsync(
                    closedLoopRequest, scope, run, unitOfWork!, cancellationToken)
                : await closedLoopOrchestrator.RunAsync(closedLoopRequest, cancellationToken);

            if (result.BudgetRejected || result.PublishBlocked)
                return;

            ArchitectureRequest? architectureRequest =
                await TryLoadArchitectureRequestAsync(run, cancellationToken);

            manifestMerger.MergeStrengtheningResult(manifest, result, architectureRequest);

            if (result.ProductFindings.Count > 0 || result.ProductRecommendations.Count > 0)
            {
                await productPublishService.PublishAsync(
                    result,
                    scope.TenantId.ToString("D"),
                    scope.WorkspaceId.ToString("D"),
                    scope.ProjectId.ToString("D"),
                    run.RunId.ToString("D"),
                    cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    ex,
                    "Closed-loop strengthening pass failed for run {RunId}; continuing without blocking commit.",
                    run.RunId);
            }
        }
    }

    private async Task<ClosedLoopReasoningRequest> BuildClosedLoopRequestAsync(
        ScopeContext scope,
        RunRecord run,
        ContextIngestionRequest request,
        bool useOwnedHeader,
        CancellationToken cancellationToken)
    {
        ArchitectureIntelligenceProductRunSourceContextLoadResult loaded = useOwnedHeader
            ? await sourceContextLoader.LoadForAuthorityRunAsync(scope, run, cancellationToken)
            : await sourceContextLoader.LoadAsync(run.RunId.ToString("D"), cancellationToken);

        if (loaded is { HasContent: true, Request: not null })
        {
            ClosedLoopReasoningRequest prepared = loaded.Request;
            prepared.PublishToProduct = true;
            prepared.ContinueFromExistingRun = false;
            return prepared;
        }

        return new ClosedLoopReasoningRequest
        {
            TenantId = run.TenantId.ToString("D"),
            WorkspaceId = run.WorkspaceId.ToString("D"),
            ProjectId = run.ProjectId,
            RunId = run.RunId.ToString("D"),
            SourceTexts =
            [
                new ClosedLoopReasoningSourceText
                {
                    FileName = "context-description.txt",
                    Content = request.Description ?? request.ProjectId,
                    ContentType = "text/plain",
                },
            ],
            PublishToProduct = true,
        };
    }

    private async Task<ArchitectureRequest?> TryLoadArchitectureRequestAsync(
        RunRecord run,
        CancellationToken cancellationToken)
    {
        if (architectureRequestRepository is null || string.IsNullOrWhiteSpace(run.ArchitectureRequestId))
            return null;

        return await architectureRequestRepository
            .GetByIdAsync(run.ArchitectureRequestId, cancellationToken);
    }

    private static bool IsGoldenCohortSystem(string systemName) =>
        systemName.StartsWith("GoldenCohort", StringComparison.OrdinalIgnoreCase);
}
