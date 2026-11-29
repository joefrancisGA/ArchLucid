using ArchLucid.Application.Common;
using ArchLucid.Application.Governance.Coverage;
using ArchLucid.Contracts.Governance.Coverage;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Governance.Coverage;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RunCoverageAcknowledgementServiceTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Write_requires_the_pack_to_match_the_current_authoring_scope(bool patch, bool sameScope)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid packId = Guid.NewGuid();
        PolicyPack pack = new()
        {
            PolicyPackId = packId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = sameScope ? scope.ProjectId : Guid.NewGuid(),
        };
        RunRecord header = new();
        Mock<ArchLucid.Persistence.Interfaces.IRunRepository> runs = new();
        runs.Setup(repository => repository.GetByIdAsync(scope, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        Mock<IPolicyPackRepository> packs = new();
        packs.Setup(repository => repository.GetByIdAsync(packId, It.IsAny<CancellationToken>())).ReturnsAsync(pack);
        Mock<IActorContext> actor = new();
        actor.Setup(context => context.GetActor()).Returns("unit-test");
        RunCoverageAcknowledgementService service = new(runs.Object, packs.Object, actor.Object, Mock.Of<IAuditService>());
        Guid runId = Guid.NewGuid();

        Task WriteAsync() => patch
            ? service.PatchPackExclusionAsync(scope, runId, packId, true, "Reviewed coverage exclusion.", CancellationToken.None)
            : service.PutAcknowledgementAsync(scope, runId, new RunAcknowledgedCoverageDocument
            {
                Entries = [new RunCoverageAcknowledgementEntry
                {
                    PolicyPackId = packId,
                    Excluded = true,
                    ExclusionReason = "Reviewed coverage exclusion.",
                }],
            }, CancellationToken.None);

        if (!sameScope)
        {
            await Assert.ThrowsAsync<ArgumentException>(WriteAsync);
            Assert.Null(header.AcknowledgedCoverageJson);
            return;
        }

        await WriteAsync();
        RunAcknowledgedCoverageDocument? stored = RunAcknowledgedCoverageJson.TryDeserialize(header.AcknowledgedCoverageJson);
        Assert.NotNull(stored);
        Assert.Equal(packId, Assert.Single(stored.Entries).PolicyPackId);
    }
}
