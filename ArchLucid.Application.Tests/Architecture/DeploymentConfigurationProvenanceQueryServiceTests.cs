using ArchLucid.Application.Architecture;
using ArchLucid.ContextIngestion.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Contracts.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentConfigurationProvenanceQueryServiceTests
{
    [Fact]
    public async Task TryGetByRunIdAsync_returns_graphs_when_context_snapshot_has_pins()
    {
        Guid runId = Guid.NewGuid();
        Guid contextSnapshotId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        ContextSnapshot snapshot = new()
        {
            SnapshotId = contextSnapshotId,
            RunId = runId,
            ProjectId = "p",
            CreatedUtc = DateTime.UtcNow,
        };
        snapshot.SourceHashes[ContextScopeMetadataKeys.DeploymentProvenanceGraphs] =
            DeploymentProvenanceGraphSnapshotCodec.Serialize([
                new DeploymentConfigurationProvenanceGraph
                {
                    DeclarationId = "decl-read",
                    SourceFormat = "terraform-show-json",
                },
            ]);

        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        runs
            .Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runId,
                ProjectId = "p",
                ContextSnapshotId = contextSnapshotId,
                CreatedUtc = DateTime.UtcNow,
            });

        Mock<IContextSnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots
            .Setup(r => r.GetByIdAsync(
                It.Is<ReadScopeTriple>(s =>
                    s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                contextSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(s => s.GetCurrentScope()).Returns(scope);

        DeploymentConfigurationProvenanceQueryService sut = new(
            runs.Object,
            snapshots.Object,
            scopes.Object);

        DeploymentConfigurationProvenanceResponse? response =
            await sut.TryGetByRunIdAsync(runId.ToString("D"), CancellationToken.None);

        response.Should().NotBeNull();
        response!.ContextSnapshotId.Should().Be(contextSnapshotId);
        response.Graphs.Should().ContainSingle(g => g.DeclarationId == "decl-read");
    }
}