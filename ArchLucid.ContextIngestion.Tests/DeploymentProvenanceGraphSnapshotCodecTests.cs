using ArchLucid.ContextIngestion.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class DeploymentProvenanceGraphSnapshotCodecTests
{
    [Fact]
    public void SerializeDeserialize_round_trips_graph()
    {
        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "module:root",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance,
                    ReferenceId = "root",
                    Name = "root",
                },
            ],
        };

        string json = DeploymentProvenanceGraphSnapshotCodec.Serialize([graph]);
        IReadOnlyList<DeploymentConfigurationProvenanceGraph> roundTrip =
            DeploymentProvenanceGraphSnapshotCodec.Deserialize(json);

        roundTrip.Should().ContainSingle();
        roundTrip[0].DeclarationId.Should().Be("decl-1");
        roundTrip[0].Nodes.Should().ContainSingle(n => n.Id == "module:root");
    }

    [Fact]
    public void ReadFromSnapshot_returns_empty_when_metadata_missing()
    {
        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "p",
            CreatedUtc = DateTime.UtcNow,
        };

        DeploymentProvenanceGraphSnapshotCodec.ReadFromSnapshot(snapshot).Should().BeEmpty();
    }
}