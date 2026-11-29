using System.Security.Claims;

using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Api.Support;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

public sealed class OperationalDependencyCoverageControllerTests
{
    [Fact]
    public async Task Denied_review_is_not_read_or_projected()
    {
        var fixture = new Fixture();
        Guid runId = Guid.NewGuid();
        fixture.Shares.Setup(gate => gate.EnsureRunReadAllowedAsync(It.IsAny<ControllerBase>(), It.IsAny<ClaimsPrincipal>(),
            fixture.Scope, runId, CancellationToken.None)).ReturnsAsync(new NotFoundResult());
        IActionResult result = await fixture.Controller.GetForRun(runId, null, null, null, null, null, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task Snapshot_header_must_match_the_exact_scope_and_id_before_any_other_read()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        fixture.BindSnapshot(snapshotId, inScope: false);
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        fixture.Shares.VerifyNoOtherCalls();
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task Optional_declaration_needs_its_own_share_decision_before_inventory_or_run_read()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        fixture.BindSnapshot(snapshotId, inScope: true);
        fixture.Shares.Setup(gate => gate.EnsureRunReadAllowedAsync(It.IsAny<ControllerBase>(), It.IsAny<ClaimsPrincipal>(),
            fixture.Scope, runId, CancellationToken.None)).ReturnsAsync(new NotFoundResult());
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            runId, Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task In_scope_inventory_returns_assessment_from_the_same_pinned_snapshot()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        const string armId = "/subscriptions/sub/resourceGroups/rg/providers/microsoft.web/sites/orders";
        var observed = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
        fixture.ReturnInventory(snapshotId, armId, observed);
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, "arm:" + armId.ToLowerInvariant(), "production",
            observed.AddDays(-1), observed.AddDays(1), "DnsConfiguration", null, null, CancellationToken.None);
        var response = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var assessment = Assert.IsType<OperationalDependencyCoverageAssessment>(response.Assessment);
        Assert.Equal(snapshotId, Assert.Single(assessment.Sources).SnapshotId);
        Assert.Equal("unknown", Assert.Single(assessment.Classes).Status);
        Assert.Contains("DnsConfiguration: unknown", assessment.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("Scoped absence: not established", assessment.ReportMarkdown, StringComparison.Ordinal);
    }

    private sealed class Fixture
    {
        public readonly ScopeContext Scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        public readonly Mock<IArchitectureShareAccessGate> Shares = new(MockBehavior.Strict);
        private readonly Mock<IAuthorityQueryService> _authority = new(MockBehavior.Strict);
        private readonly Mock<IArchitectureDiagramReconciliationRepository> _reconciliation = new(MockBehavior.Strict);
        private readonly Mock<IRunRepository> _runs = new(MockBehavior.Strict);
        private readonly Mock<IGraphSnapshotRepository> _graphs = new(MockBehavior.Strict);
        private readonly Mock<IAzureInventorySnapshotRepository> _inventory = new(MockBehavior.Strict);

        public OperationalDependencyCoverageController Controller => new(
            Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == Scope), Shares.Object,
            _inventory.Object, _authority.Object, Mock.Of<IManifestHashService>(),
            _reconciliation.Object, Mock.Of<IInfraEvidenceRunReadAccess>(),
            new OperationalDependencyGraphQuery(_runs.Object, _graphs.Object, _inventory.Object))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        public void BindSnapshot(Guid id, bool inScope) => _inventory.Setup(repo => repo.TryGetBySnapshotIdAsync(
            Scope, id, CancellationToken.None)).ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ProjectId = inScope ? Scope.ProjectId : Guid.NewGuid(),
            }).Verifiable();

        public void ReturnInventory(Guid id, string armId, DateTimeOffset observed)
        {
            BindSnapshot(id, inScope: true);
            _reconciliation.Setup(repo => repo.ListRunIdsBySnapshotAsync(Scope.TenantId, id, CancellationToken.None))
                .ReturnsAsync(Array.Empty<Guid>());
            _inventory.Setup(repo => repo.TryGetCanonicalSnapshotDetailAsync(It.Is<ScopeContext>(candidate =>
                candidate.TenantId == Scope.TenantId && candidate.WorkspaceId == Scope.WorkspaceId && candidate.ProjectId == Scope.ProjectId),
                id, CancellationToken.None)).ReturnsAsync(new AzureInventorySnapshotDetailReadModel
                {
                    Header = new AzureInventorySnapshotRecord
                    {
                        SnapshotId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
                        CapturedUtc = observed.UtcDateTime, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                    },
                    Resources = [new AzureInventoryResourceRecord
                    {
                        SnapshotId = id, TenantId = Scope.TenantId, AzureResourceId = armId, ResourceType = "Microsoft.Web/sites",
                    }],
                });
        }

        public void VerifyNoMaterialReads()
        {
            _authority.VerifyNoOtherCalls();
            _reconciliation.VerifyNoOtherCalls();
            _runs.VerifyNoOtherCalls();
            _graphs.VerifyNoOtherCalls();
            _inventory.Verify();
            _inventory.Verify(repo => repo.TryGetCanonicalSnapshotDetailAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
