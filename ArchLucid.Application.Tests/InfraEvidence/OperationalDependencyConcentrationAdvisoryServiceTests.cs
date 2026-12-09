using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class OperationalDependencyConcentrationAdvisoryServiceTests
{
    [Fact]
    public void TryPreview_reports_definite_critical_outage_on_single_dependency_loss()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid snapshotId = Guid.NewGuid();
        OperationalDependencyConcentrationPreviewRequest request = new()
        {
            TopologyComplete = true,
            Nodes =
            [
                new() { Id = "critical-service", Critical = true, Requires = [["shared-dns"]] },
                new() { Id = "shared-dns", Critical = false, Requires = [] },
            ],
            Contingencies = [new() { UnavailableDependencyIds = ["shared-dns"] }],
        };

        OperationalDependencyConcentrationPreviewResponse? response =
            OperationalDependencyConcentrationAdvisoryService.TryPreview(scope, snapshotId, request);

        response.Should().NotBeNull();
        response!.Cases.Should().ContainSingle();
        response.Cases[0].DefiniteNewCriticalOutages.Should().Contain("critical-service");
        response.AuthorizesExecution.Should().BeFalse();
    }
}