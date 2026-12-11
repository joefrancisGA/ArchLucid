using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailBuyerMapperWireSafetyTests
{
    private static readonly JsonSerializerOptions WireOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [Fact]
    public void Map_serialized_buyer_summary_has_no_forbidden_wire_properties()
    {
        RunDetailDto source = BuildOperatorHeavyRunDetail();
        BuyerRunDetailSummaryDto mapped = RunDetailBuyerMapper.Map(source);

        BuyerProofSurfaceJsonPropertyGuard.AssertBuyerSummaryWireSafe(mapped, WireOptions);
    }

    [Fact]
    public void Map_finding_summaries_omit_payload_and_rationale_on_wire()
    {
        RunDetailDto source = BuildOperatorHeavyRunDetail();
        BuyerRunDetailSummaryDto mapped = RunDetailBuyerMapper.Map(source);

        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(mapped, WireOptions);
        string json = System.Text.Encoding.UTF8.GetString(utf8);

        json.Should().NotContain("\"payload\"", "buyer finding rows must not leak operator payloads");
        json.Should().NotContain("\"rationale\"", "buyer finding rows must not leak operator rationale");
    }

    private static RunDetailDto BuildOperatorHeavyRunDetail()
    {
        Guid runId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        return new RunDetailDto
        {
            Run = new RunRecord
            {
                RunId = runId,
                ProjectId = "project",
                ScopeProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                ContextSnapshotId = Guid.NewGuid(),
                GraphSnapshotId = Guid.NewGuid(),
                FindingsSnapshotId = Guid.NewGuid(),
                GoldenManifestId = Guid.NewGuid(),
            },
            ContextSnapshot = new ContextSnapshot { SnapshotId = Guid.NewGuid() },
            GraphSnapshot = new GraphSnapshot(),
            FindingsSnapshot = new FindingsSnapshot
            {
                Findings =
                [
                    new Finding
                    {
                        FindingId = "f-1",
                        Title = "Leak check",
                        Category = "Security",
                        Severity = FindingSeverity.Critical,
                        Rationale = "secret rationale",
                        Payload = new { token = "secret" },
                    },
                ],
            },
            GoldenManifest = new ManifestDocument { RunId = runId, ManifestHash = "hash" },
            Results =
            [
                new AgentResult
                {
                    ResultId = "r1",
                    TaskId = "task-1",
                    RunId = runId.ToString("N"),
                    AgentType = Contracts.Common.AgentType.Topology,
                },
            ],
            EngineProvenance = new ReviewRunEngineProvenance { ProviderKind = "azure-openai" },
            ExecutionFlavorBuyerSummary = "Simulator",
            AgentExecutionOutcomes =
            [
                new AgentExecutionOutcome
                {
                    AgentType = Contracts.Common.AgentType.Topology,
                    Outcome = AgentExecutionOutcomeKind.Succeeded,
                },
            ],
        };
    }
}