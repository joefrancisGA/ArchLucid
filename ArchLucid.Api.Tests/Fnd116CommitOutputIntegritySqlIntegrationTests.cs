using System.Net;
using System.Text.Json;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.Governance;
using ArchLucid.Core.Analysis;

using FluentAssertions;

namespace ArchLucid.Api.Tests;

/// <summary>
///     SQL-backed HTTP twin for portable oracle <c>commit-output-integrity-conflict-gate</c> (FND-116).
/// </summary>
[Trait("Category", "Slow")]
[Trait("Suite", "Core")]
public sealed class Fnd116CommitOutputIntegritySqlIntegrationTests(
    FinalizeConflictSqlIntegrationApiFactory factory)
    : IntegrationTestBase(factory), IClassFixture<FinalizeConflictSqlIntegrationApiFactory>
{
    [SkippableFact]
    public async Task Commit_blocking_merge_engine_failure_maps_evidence_conflict_on_finalize()
    {
        string runId = await CreateExecutedRunIdAsync(
            TestRequestIds.ForScenario(nameof(Fnd116CommitOutputIntegritySqlIntegrationTests)));

        await FinalizeConflictSqlIntegrationFixture.PinWorkingDeskModeForDevUserAsync(Factory);
        await FinalizeConflictSqlIntegrationFixture.PinCommitBlockingMergeEngineFailureAsync(Factory, runId);

        HttpResponseMessage finalizeResponse = await Client.PostFinalizeForTestAsync(Factory, runId);

        JsonElement problem = await finalizeResponse.AssertProblemElementForTestAsync(HttpStatusCode.Conflict);
        problem.GetProperty("detail").GetString().Should().Contain(AuthorityAnalysisCoverage.EvidenceConflictMessage);
    }

    [SkippableFact]
    public async Task Get_readiness_with_commit_blocking_merge_engine_failure_matches_finalize_detail()
    {
        string runId = await CreateExecutedRunIdAsync(
            TestRequestIds.ForScenario(nameof(Fnd116CommitOutputIntegritySqlIntegrationTests)));

        await FinalizeConflictSqlIntegrationFixture.PinWorkingDeskModeForDevUserAsync(Factory);
        await FinalizeConflictSqlIntegrationFixture.PinCommitBlockingMergeEngineFailureAsync(Factory, runId);

        FinalizeReadinessResult readiness = await Client.GetFinalizeReadinessAsync(runId, JsonOptions);

        readiness.ReadyToFinalize.Should().BeFalse();
        readiness.BlockedReasonSummary.Should().Contain(AuthorityAnalysisCoverage.EvidenceConflictMessage);

        HttpResponseMessage finalizeResponse = await Client.PostFinalizeForTestAsync(Factory, runId);

        JsonElement problem = await finalizeResponse.AssertProblemElementForTestAsync(HttpStatusCode.Conflict);
        problem.GetProperty("detail").GetString().Should().Contain(readiness.BlockedReasonSummary);
    }

    private async Task<string> CreateExecutedRunIdAsync(string requestIdPrefix)
    {
        HttpResponseMessage createResponse = await Client.PostArchitectureRequestForTestAsync(
            TestRequestFactory.CreateArchitectureRequest(requestIdPrefix + Guid.NewGuid().ToString("N")[..8]));

        CreateRunResponseDto created = await createResponse.ReadJsonForTestAsync<CreateRunResponseDto>(JsonOptions);
        string runId = created.Run.RunId;

        await Client.PostExecuteUnlessAuthorityPipelineCompleteAsync(runId);

        return runId;
    }
}