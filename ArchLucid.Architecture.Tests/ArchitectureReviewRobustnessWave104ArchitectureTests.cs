using FluentAssertions;

namespace ArchLucid.Architecture.Tests;

/// <summary>
///     Guard wiring for wave-104 architecture create/review robustness suggestions 1233–1244.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ArchitectureReviewRobustnessWave104ArchitectureTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    [Fact]
    public void Suggestion1233_1234_workspace_prior_compare_lifecycle_incomplete_blocked_reason_mappers()
    {
        string workspaceContext = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Authority/RunDetailPageBundleController.WorkspaceContext.cs");
<<<<<<< HEAD
        string workspaceContextReadService = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Application/Runs/RunDetailWorkspaceContextBundleReadService.cs");
=======
        string workspaceContextBundleReadService = ArchitectureSourceProbe.ReadCsTypeFamily(
            "ArchLucid.Application/Runs/RunDetailWorkspaceContextBundleReadService.cs");
>>>>>>> origin/master
        string priorCompareReadService = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Application/Runs/RunDetailWorkspacePriorCompareReadService.cs");
        string priorCompareBlockedReasonMapper = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Application/Runs/RunDetailPriorCompareBlockedReasonMapper.cs");
        string bundleSealedManifestGuard = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Authority/RunDetailPageBundleController.SealedManifestGuard.cs");

        workspaceContext.Should().Contain("_workspaceContextBundleReadService");
<<<<<<< HEAD
        workspaceContextReadService.Should().Contain("_workspacePriorCompareReadService");
=======
        workspaceContext.Should().Contain("PriorCommittedRunComparisonBlockedReason");
        workspaceContextBundleReadService.Should().Contain("_workspacePriorCompareReadService");
>>>>>>> origin/master
        priorCompareReadService.Should().Contain("LoadScopedRunPairAsync");
        priorCompareBlockedReasonMapper.Should().Contain("LeftLifecycleIncomplete");
        priorCompareBlockedReasonMapper.Should().Contain("RightLifecycleIncomplete");
        bundleSealedManifestGuard.Should().Contain("MapRunDetailPageBundlePriorCompareSealedManifestBlockedReason");
    }

    [Fact]
    public void Suggestion1235_1239_recommendation_learning_saved_views_and_insight_signal_sealed_manifest_mappers()
    {
        string recLearningMutate = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Advisory/RecommendationLearningController.Mutate.cs");
        string recLearningOps = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Advisory/RecommendationLearningController.Ops.cs");
        string recLearningGuard = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Advisory/RecommendationLearningController.SealedManifestGuard.cs");
        string savedViews = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Operator/OperatorSavedViewsController.cs");
        string savedViewsGuard = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Operator/OperatorSavedViewsController.SealedManifestGuard.cs");
        string insightSignal = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Findings/FindingInsightSignalController.cs");
        string insightSignalGuard = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Api/Controllers/Findings/FindingInsightSignalController.SealedManifestGuard.cs");

        recLearningMutate.Should().Contain("MapRecommendationLearningSealedManifestConflict");
        recLearningOps.Should().Contain("MapRecommendationLearningSealedManifestConflict");
        recLearningGuard.Should().Contain("MapRecommendationLearningSealedManifestConflict");
        savedViews.Should().Contain("MapOperatorSavedViewsSealedManifestConflict");
        savedViewsGuard.Should().Contain("MapOperatorSavedViewsSealedManifestConflict");
        insightSignal.Should().Contain("EnsureFindingInsightSignalRunSealedManifestAllowedAsync");
        insightSignalGuard.Should().Contain("MapFindingInsightSignalSealedManifestConflict");
    }

    [Fact]
    public void Suggestion1240_1244_holistic_ask_insight_recommendation_learning_and_saved_view_blocked_reason_wiring()
    {
        string holisticApi = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "api", "holistic-critic-api.ts"));
        string holisticBlocked = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "lib",
                "explain",
                "holistic-critic-blocked-reason.ts"));
        string findingAskApi = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "api", "finding-ask-api.ts"));
        string findingAskBlocked = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "findings", "finding-ask-blocked-reason.ts"));
        string insightSignalApi = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "api", "finding-insight-signal-api.ts"));
        string insightSignalBlocked = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "lib",
                "findings",
                "finding-insight-signal-mutation-blocked-reason.ts"));
        string recLearningOpsApi = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "lib",
                "api",
                "recommendation-learning-operational-api.ts"));
        string recLearningReplayApi = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "api", "recommendation-replay-api.ts"));
        string recLearningBlocked = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "lib",
                "internal",
                "recommendation-learning-mutation-blocked-reason.ts"));
        string savedViewsApi = File.ReadAllText(
            Path.Combine(RepoRoot, "archlucid-ui", "src", "lib", "api", "operator-saved-views.ts"));
        string savedViewsBlocked = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "lib",
                "operator",
                "operator-saved-view-mutation-blocked-reason.ts"));

        holisticApi.Should().Contain("holisticCriticBlockedReason");
        holisticBlocked.Should().Contain("holisticCriticBlockedReason");
        findingAskApi.Should().Contain("findingAskBlockedReason");
        findingAskBlocked.Should().Contain("findingAskBlockedReason");
        insightSignalApi.Should().Contain("findingInsightSignalMutationBlockedReason");
        insightSignalBlocked.Should().Contain("findingInsightSignalMutationBlockedReason");
        recLearningOpsApi.Should().Contain("recommendationLearningMutationBlockedReason");
        recLearningReplayApi.Should().Contain("recommendationLearningMutationBlockedReason");
        recLearningBlocked.Should().Contain("recommendationLearningMutationBlockedReason");
        savedViewsApi.Should().Contain("operatorSavedViewMutationBlockedReason");
        savedViewsBlocked.Should().Contain("operatorSavedViewMutationBlockedReason");
    }
}
