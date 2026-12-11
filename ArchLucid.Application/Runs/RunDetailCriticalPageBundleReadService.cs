using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Runs;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IRunDetailCriticalPageBundleReadService" />
public sealed class RunDetailCriticalPageBundleReadService(
    IAuthorityQueryService queryService,
    IAuthorityRunDetailReadService authorityRunDetailReadService,
    IArtifactQueryService artifactQueryService,
    IFindingVerificationReportQueryService findingVerificationReportQueryService,
    IManifestHashService manifestHashService) : IRunDetailCriticalPageBundleReadService
{
    private readonly IAuthorityQueryService _queryService =
        queryService ?? throw new ArgumentNullException(nameof(queryService));

    private readonly IAuthorityRunDetailReadService _authorityRunDetailReadService =
        authorityRunDetailReadService ?? throw new ArgumentNullException(nameof(authorityRunDetailReadService));

    private readonly IArtifactQueryService _artifactQueryService =
        artifactQueryService ?? throw new ArgumentNullException(nameof(artifactQueryService));

    private readonly IFindingVerificationReportQueryService _findingVerificationReportQueryService =
        findingVerificationReportQueryService
        ?? throw new ArgumentNullException(nameof(findingVerificationReportQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    public async Task<RunDetailCriticalPageBundleReadModel?> TryBuildAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        RunDetailDto? detail = await _queryService
            .GetRunDetailForBuyerSummaryAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (detail is null)
            return null;

        return await BuildFromBuyerSummaryProjectionAsync(scope, runId, detail, cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<RunDetailCriticalPageBundleReadModel> TryBuildFromBuyerSummaryProjectionAsync(
        ScopeContext scope,
        Guid runId,
        RunDetailDto buyerSummaryProjection,
        CancellationToken cancellationToken = default) =>
        BuildFromBuyerSummaryProjectionAsync(scope, runId, buyerSummaryProjection, cancellationToken);

    private async Task<RunDetailCriticalPageBundleReadModel> BuildFromBuyerSummaryProjectionAsync(
        ScopeContext scope,
        Guid runId,
        RunDetailDto detail,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(detail);
        ArgumentNullException.ThrowIfNull(detail.Run);

        Guid? manifestId = detail.Run.GoldenManifestId;
        ManifestSummaryDto? manifest = null;

        if (manifestId is Guid pinnedId)
        {
            Task<ManifestSummaryDto?> summaryTask =
                _queryService.GetManifestSummaryAsync(scope, pinnedId, cancellationToken);
            Task<RunDetailDto?> pinnedTask =
                _queryService.GetRunDetailForManifestCompareAsync(scope, runId, cancellationToken);
            await Task.WhenAll(summaryTask, pinnedTask).ConfigureAwait(false);

            manifest = await summaryTask.ConfigureAwait(false);
            RunDetailDto? pinnedDetail = await pinnedTask.ConfigureAwait(false);

            if (manifest is null)
            {
                throw new ConflictException(
                    $"Run '{runId:D}' references a missing golden manifest '{pinnedId:D}'.");
            }

            SealedManifestReadGuard.EnsureManifestSummaryBindingAndHashesOrThrow(
                scope, pinnedId, manifest, pinnedDetail?.GoldenManifest,
                pinnedDetail, _manifestHashService);
        }

        BuyerRunDetailSummaryDto buyerSummary = await _authorityRunDetailReadService
            .ToBuyerSummaryResponseAsync(detail, cancellationToken)
            .ConfigureAwait(false);

        Task<RunSummaryDto?> progressTask =
            _queryService.GetRunSummaryAsync(scope, runId, cancellationToken);

        Task<IReadOnlyList<ArtifactDescriptor>> artifactsTask = manifestId.HasValue
            ? _artifactQueryService.ListArtifactsByManifestIdAsync(scope, manifestId.Value, cancellationToken)
            : Task.FromResult<IReadOnlyList<ArtifactDescriptor>>([]);

        Task<IReadOnlyList<ArtifactDescriptor>> verificationArtifactsTask =
            _findingVerificationReportQueryService.ListArtifactDescriptorsByRunAsync(
                scope, runId, cancellationToken);

        await Task.WhenAll(progressTask, artifactsTask, verificationArtifactsTask)
            .ConfigureAwait(false);

        RunSummaryDto? progress = await progressTask.ConfigureAwait(false);
        IReadOnlyList<ArtifactDescriptor> artifacts = await artifactsTask.ConfigureAwait(false);
        IReadOnlyList<ArtifactDescriptor> verificationArtifacts =
            await verificationArtifactsTask.ConfigureAwait(false);

        return new RunDetailCriticalPageBundleReadModel
        {
            BuyerSummary = buyerSummary,
            ProgressSummary = progress,
            ManifestSummary = manifest,
            ManifestId = manifestId,
            ManifestArtifacts = artifacts,
            VerificationArtifacts = verificationArtifacts,
        };
    }
}