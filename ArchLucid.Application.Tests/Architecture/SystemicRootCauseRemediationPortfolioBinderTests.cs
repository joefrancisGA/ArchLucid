using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCauseRemediationPortfolioBinderTests
{
    [Fact]
    public void Apply_links_causes_by_parsed_finding_guid()
    {
        Guid finding = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RemediationPortfolioProposal proposal = new(
            new PortfolioBinding(
                ProjectSnapshotScopeKey.Create(project, Guid.NewGuid()),
                new string('a', 32),
                "policy",
                "engine",
                "risk"),
            DependenciesComplete: true,
            Actions: [],
            Causes:
            [
                new PortfolioCauseProposal(
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    [finding],
                    PortfolioSupport.Reviewed,
                    [new PortfolioEvidenceReference(PortfolioEvidenceKind.Finding, finding, new string('b', 64))]),
            ],
            Scenarios: [],
            Relationships: [],
            Coverage: []);

        SystemicRootCauseRemediationLayerOption option = new()
        {
            OptionId = "resource:test",
            Layer = RemediationCausalLayerKind.Resource,
            AffectedFindingIds = [finding.ToString("D")],
        };

        SystemicRootCauseRemediationAdvisoryResponse response = new()
        {
            LayerOptions = [option],
        };

        SystemicRootCauseRemediationPortfolioBinder.Apply(
            response,
            proposal,
            new string('c', 64));

        option.LinkedPortfolioCauseKeys.Should().ContainSingle().Which.Should().Be("11111111-1111-1111-1111-111111111111");
        option.PortfolioEvidenceSha256.Should().ContainSingle();
    }
}