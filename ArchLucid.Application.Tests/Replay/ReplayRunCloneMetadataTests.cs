using ArchLucid.Application.Replay;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

namespace ArchLucid.Application.Tests.Replay;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ReplayRunCloneMetadataTests
{
    [Fact]
    public void Evidence_clone_preserves_grounding_diagnostics_without_sharing_the_list()
    {
        AgentEvidencePackage source = new()
        {
            RunId = "source",
            EvidencePackageId = "evidence",
            StructuralGroundingDropLog = ["grounding entry"],
        };

        AgentEvidencePackage clone = new ReplayRunCloneStage().CloneEvidenceForReplay(source, "replay");

        Assert.Equal("replay", clone.RunId);
        Assert.Equal("evidence", clone.EvidencePackageId);
        Assert.Equal(source.StructuralGroundingDropLog, clone.StructuralGroundingDropLog);
        Assert.NotSame(source.StructuralGroundingDropLog, clone.StructuralGroundingDropLog);
    }

    [Fact]
    public void Task_clone_preserves_routing_overrides_but_resets_execution_identity_and_state()
    {
        AgentTask source = new()
        {
            TaskId = "source-task",
            RunId = "source",
            AgentType = AgentType.Topology,
            AgentTypeKey = "custom-topology",
            ModelTierOverride = LlmModelTier.Economy,
            AllowedTools = ["custom-topology"],
            AllowedSources = ["allowed-evidence"],
            CompletedUtc = DateTime.UnixEpoch,
        };

        AgentTask clone = Assert.Single(new ReplayRunCloneStage().CloneTasksForReplay([source], "replay"));

        Assert.Equal("replay", clone.RunId);
        Assert.NotEqual(source.TaskId, clone.TaskId);
        Assert.Equal(AgentTaskStatus.Created, clone.Status);
        Assert.Null(clone.CompletedUtc);
        Assert.Equal(source.AgentTypeKey, clone.AgentTypeKey);
        Assert.Equal(source.ModelTierOverride, clone.ModelTierOverride);
        Assert.Equal(source.AllowedTools, clone.AllowedTools);
        Assert.Equal(source.AllowedSources, clone.AllowedSources);
        Assert.NotSame(source.AllowedTools, clone.AllowedTools);
        Assert.NotSame(source.AllowedSources, clone.AllowedSources);
    }
}
