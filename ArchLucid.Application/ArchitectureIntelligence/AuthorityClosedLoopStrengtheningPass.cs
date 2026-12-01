using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Requests;
using ArchLucid.Decisioning.Services;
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
    ILogger<AuthorityClosedLoopStrengtheningPass> logger,
    IArchitectureKnowledgeModelAccess knowledgeModelAccess) : IAuthorityClosedLoopStrengtheningPass
{
    public bool CanPrepareInlinePublication(RunRecord run, ContextIngestionRequest request) =>
        run.ArchitectureId is null && run.GoldenManifestId is null && run.GraphSnapshotId is null &&
        run.FindingsSnapshotId is null && IsStrengtheningEnabled(request);

    public async Task<AuthorityClosedLoopPublication?> PrepareInlinePublicationAsync(
        ScopeContext scope, RunRecord run, ContextIngestionRequest request,
        IArchLucidUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        if (run.ArchitectureId is not null || run.GoldenManifestId is not null || run.FindingsSnapshotId is not null)
            throw new InvalidOperationException("An inline publication must target a new Authority run with unsealed findings.");

        AuthorityClosedLoopPreparation prepared;
        AuthorityClosedLoopPublication? publication = null;
        try
        {
            ClosedLoopReasoningRequest closedLoopRequest =
                await BuildClosedLoopRequestAsync(scope, run, request, useOwnedHeader: true, cancellationToken);
            prepared = await closedLoopOrchestrator.PrepareForNewAuthorityRunAsync(
                closedLoopRequest, scope, run, unitOfWork, cancellationToken);

            ClosedLoopReasoningResult result = prepared.Review;
            if (!result.BudgetRejected && !result.PublishBlocked && !result.CacheHit)
            {
                // An unlinked run cannot independently corroborate architecture-bound inventory claims.
                result.ProductFindings = ArchitectureIntelligenceProductPublishService
                    .FilterForUnlinkedAuthorityRun(AuthorityFindingAuthorityGate.ForAuthoritySnapshotMerge(result.ProductFindings));
                publication = new AuthorityClosedLoopPublication(result, await TryLoadArchitectureRequestAsync(run, cancellationToken));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Warning))
                logger.LogWarning(ex, "Closed-loop preparation failed for Authority run {RunId}; continuing with its original findings.", run.RunId);
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        // Enlisted writes stay outside the fallback. The pipeline must roll back on a write failure.
        if (prepared.ModelToSave is { } model)
            await knowledgeModelAccess.SaveForNewAuthorityRunAsync(scope, run, model, unitOfWork, cancellationToken);

        return publication;
    }

    public void MergePreparedPublication(ManifestDocument manifest, AuthorityClosedLoopPublication publication) =>
        manifestMerger.MergeStrengtheningResult(manifest, publication.Result, publication.Request);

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

        if (!IsStrengtheningEnabled(request))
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

            if (result.BudgetRejected || result.PublishBlocked || result.CacheHit)
                return;

            ArchitectureRequest? architectureRequest =
                await TryLoadArchitectureRequestAsync(run, cancellationToken);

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

            // The product publisher removes findings whose scoped evidence no longer supports the claim.
            manifestMerger.MergeStrengtheningResult(manifest, result, architectureRequest);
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
            ProjectId = useOwnedHeader ? scope.ProjectId.ToString("D") : run.ProjectId,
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

    private bool IsStrengtheningEnabled(ContextIngestionRequest request)
    {
        ArchitectureIntelligencePipelineOptions current = options.CurrentValue;
        return current.StrengthenAllReviewPackages || (current.StrengthenDefaultPackage &&
            request.ProjectId.StartsWith("GoldenCohort", StringComparison.OrdinalIgnoreCase));
    }
}
