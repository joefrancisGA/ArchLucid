using ArchLucid.Application.Runs.Feasibility;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Orchestration.Pipeline;

[Trait("Category", "Unit")]
public sealed class ArchitectureRequestIntakeTrailProviderTests
{
    [Theory]
    [InlineData("draft-intake", true)]
    [InlineData("direct", false)]
    public async Task Loaded_run_keeps_only_draft_intake_provenance_without_reloading_header(
        string source, bool returnsTrail)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        RunRecord run = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ArchitectureRequestId = "scoped-intake",
        };
        TransparencyTrail trail = new();
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IArchitectureRequestRepository> requests = new(MockBehavior.Strict);
        requests.Setup(r => r.GetByIdAsync("scoped-intake", CancellationToken.None))
            .ReturnsAsync(new ArchitectureRequest { RequestSource = source, IntakeTransparencyTrail = trail });
        ArchitectureRequestIntakeTrailProvider provider = new(
            Mock.Of<IScopeContextProvider>(), runs.Object, requests.Object);

        TransparencyTrail? result = await provider.TryGetTransparencyTrailForLoadedRunAsync(scope, ArchitectureRequestIntakeTrailProvider.ToHeader(run), CancellationToken.None);

        Assert.Same(returnsTrail ? trail : null, result);
        requests.Verify(r => r.GetByIdAsync("scoped-intake", CancellationToken.None), Times.Once);

        run.ScopeProjectId = Guid.NewGuid();
        Assert.Null(await provider.TryGetTransparencyTrailForLoadedRunAsync(scope, ArchitectureRequestIntakeTrailProvider.ToHeader(run), CancellationToken.None));
        requests.VerifyNoOtherCalls();
        runs.VerifyNoOtherCalls();
    }
}
