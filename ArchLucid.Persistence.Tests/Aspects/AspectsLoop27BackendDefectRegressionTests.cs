using System.Text.Json;

using ArchLucid.Contracts.ProductLearning.Planning;
using ArchLucid.Persistence.Coordination.ProductLearning.Planning;
using ArchLucid.Persistence.Cosmos;

using Microsoft.Azure.Cosmos;

namespace ArchLucid.Persistence.Tests.Aspects;

/// <summary>
///     Focused regressions for ASPECTS loop27 backend defects (47333, 47334, 47358, 47423).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AspectsLoop27BackendDefectRegressionTests
{
    [Fact]
    public void DeserializeActionSteps_rejects_duplicate_ordinals_from_persisted_json()
    {
        string json = JsonSerializer.Serialize(
            new[]
            {
                new ProductLearningImprovementPlanActionStep
                {
                    Ordinal = 1,
                    ActionType = "review",
                    Description = "first",
                },
                new ProductLearningImprovementPlanActionStep
                {
                    Ordinal = 1,
                    ActionType = "review",
                    Description = "duplicate ordinal",
                },
            });

        Action act = () => ProductLearningPlanningJsonSerializer.DeserializeActionSteps(json);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Duplicate action Ordinal*");
    }

    [Fact]
    public void ArchitectureRunExists_sql_requires_plan_tenant_triple()
    {
        string sql = ProductLearningPlanningPlanLinkSql.ArchitectureRunExistsInScope;

        sql.Should().Contain("TenantId = @TenantId");
        sql.Should().Contain("WorkspaceId = @WorkspaceId");
        sql.Should().Contain("ProjectId = @ProjectId");
        sql.Should().Contain("RunId = @RunId");
    }

    [Fact]
    public void CommitRunIdempotencyRepository_uses_SqlRunIdMapping_for_RunId_parameters()
    {
        string source = ReadRepoFile("ArchLucid.Persistence/Data/Repositories/CommitRunIdempotencyRepository.cs");

        source.Should().Contain("SqlRunIdMapping.ToSqlRunId(runId)");
        source.Should().NotContain("RunId = runId");
    }

    [Fact]
    public void Cosmos_archived_trace_purge_query_matches_sql_archivedUtc_semantics()
    {
        QueryDefinition query = CosmosAgentTraceQueryCore.ArchivedBeforePurgeQuery("2026-01-01T00:00:00.0000000Z", 500);

        query.QueryText.Should().Contain("IS_DEFINED(c.archivedUtc)");
        query.QueryText.Should().Contain("c.archivedUtc < @archivedBeforeUtc");
        query.QueryText.Should().Contain("TOP @lim");
    }

    [Fact]
    public void Cosmos_hard_delete_implements_batched_physical_delete()
    {
        string source = ReadRepoFile("ArchLucid.Persistence/Cosmos/CosmosAgentExecutionTraceRepository.HardDelete.cs");

        source.Should().Contain("DeleteItemAsync");
        source.Should().NotContain("Task.FromResult(0)");
    }

    private static string ReadRepoFile(string relativePath)
    {
        DirectoryInfo? dir = new(Directory.GetCurrentDirectory());

        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, relativePath);

            if (File.Exists(candidate))
                return File.ReadAllText(candidate);

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Repository root not found for " + relativePath);
    }
}