using System.Net;

using ArchLucid.Api.ProblemDetails;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Golden HTTP contracts for run-detail page bundles: stable 404 + sealed-manifest 409 ProblemDetails
///     aligned with <see cref="HarnessGoldenPathSmokeTests" /> and UI blocked-reason messaging.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class RunDetailPageBundleHttpContractGoldenTests(ArchLucidApiFactory factory) : IntegrationTestBase(factory)
{
    private const string CriticalSegment = "critical-page-bundle";

    private const string TimelinesSegment = "timelines-bundle";

    private const string WorkspaceSegment = "workspace-context-bundle";

    public static TheoryData<string> PageBundleSegments { get; } = new()
    {
        CriticalSegment,
        TimelinesSegment,
        WorkspaceSegment,
    };

    [SkippableTheory]
    [MemberData(nameof(PageBundleSegments))]
    public async Task Unknown_run_page_bundle_returns_run_not_found_problem(string bundleSegment)
    {
        HttpResponseMessage response = await Client.GetAuthorityReviewBundleHttpAsync(
            HarnessWellKnownGuids.UnknownAuthorityRunForSmoke,
            bundleSegment);

        await response.AssertProblemForTestAsync(
            HttpStatusCode.NotFound,
            ProblemTypes.RunNotFound,
            detailContains: HarnessWellKnownGuids.UnknownAuthorityRunForSmoke.ToString("D"));
    }

    [SkippableTheory]
    [MemberData(nameof(PageBundleSegments))]
    public async Task Sealed_manifest_hash_mismatch_returns_conflict_problem(string bundleSegment)
    {
        FinalizedRun finalized = await ArrangeFinalizedAsync();
        Guid runId = finalized.RunGuid;

        await HarnessGoldenManifestStoredHashTamperSupport.CorruptStoredManifestHashForScopedRunAsync(
            Factory,
            runId);

        HttpResponseMessage response = await Client.GetAuthorityReviewBundleHttpAsync(runId, bundleSegment);

        await response.AssertProblemForTestAsync(
            HttpStatusCode.Conflict,
            ProblemTypes.Conflict,
            detailContains: "sealed manifest hash does not match");
    }
}