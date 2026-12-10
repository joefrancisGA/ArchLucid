using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCauseRemediationAdvisoryServiceTests
{
    [Fact]
    public async Task TryGetByRunIdAsync_dedupes_overlapping_symptoms_and_recommends_confirmed_shared_module()
    {
        SystemicRootCauseCandidate shared = new()
        {
            CandidateId = "cand-a",
            AttributionStatus = SystemicRootCauseAttributionStatus.Confirmed,
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            SourceDeclarationId = "decl",
            SharedModuleNodeId = "module:x",
            SharedModuleReferenceId = "module.shared",
            CorrelatedFindingIds = ["finding-1", "finding-2"],
            CorrelatedAttackPathIds = ["path-1"],
            CorrelatedCutPointIds = ["cut-1"],
        };

        SystemicRootCauseCandidate sibling = new()
        {
            CandidateId = "cand-c",
            AttributionStatus = SystemicRootCauseAttributionStatus.Confirmed,
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            SourceDeclarationId = "decl",
            SharedModuleNodeId = "module:y",
            SharedModuleReferenceId = "module.shared.other",
            CorrelatedFindingIds = ["finding-1"],
        };

        SystemicRootCauseRemediationAdvisoryService service = CreateService(new SystemicRootCauseCandidateResponse
        {
            Candidates = [shared, sibling],
        });
        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await service.TryGetByRunIdAsync("run");

        advisory.Should().NotBeNull();
        advisory!.AuthorizesExecution.Should().BeFalse();
        advisory.BenefitDedup!.DedupedFindingCount.Should().Be(2);
        advisory.BenefitDedup.RawCorrelatedFindingCount.Should().Be(3);
        advisory.BenefitDedup.DedupedModeledCoveragePoints.Should().Be(7);
        advisory.BenefitDedup.ResourceLayerDoubleCountedPoints.Should().BeGreaterThan(
            advisory.BenefitDedup.DedupedModeledCoveragePoints);
        advisory.RecommendedOptionId.Should().Be("shared-module:cand-a");

        SystemicRootCauseRemediationLayerOption moduleOption = advisory.LayerOptions
            .Should().ContainSingle(row => row.OptionId == "shared-module:cand-a").Subject;
        moduleOption.RequiresHumanApproval.Should().BeFalse();
        moduleOption.ModeledCoveragePoints.Should().Be(7);

        advisory.LayerOptions.Count(row => row.Layer == RemediationCausalLayerKind.Resource).Should().Be(3);
    }

    [Fact]
    public async Task TryGetByRunIdAsync_requires_human_approval_when_cause_not_confirmed()
    {
        SystemicRootCauseCandidate candidate = new()
        {
            CandidateId = "cand-b",
            AttributionStatus = SystemicRootCauseAttributionStatus.Inconclusive,
            SharedCauseKind = DeploymentProvenanceSystemicRootCauseAnalyzer.SharedCauseKindTerraformModuleInstance,
            SourceDeclarationId = "decl",
            SharedModuleNodeId = "module:x",
            SharedModuleReferenceId = "module.shared",
            CorrelatedFindingIds = ["finding-1"],
        };

        SystemicRootCauseRemediationAdvisoryService service = CreateService(new SystemicRootCauseCandidateResponse
        {
            Candidates = [candidate],
        });
        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await service.TryGetByRunIdAsync("run");

        advisory!.RecommendedOptionId.Should().Be("resource:cand-b:finding-1");
        advisory.LayerOptions.Single(row => row.OptionId == "shared-module:cand-b").RequiresHumanApproval.Should().BeTrue();
    }

    private static SystemicRootCauseRemediationAdvisoryService CreateService(SystemicRootCauseCandidateResponse response)
    {
        Mock<ISystemicRootCauseCandidateQueryService> query = new();
        query.Setup(service => service.TryGetByRunIdAsync("run", It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        return new SystemicRootCauseRemediationAdvisoryService(
            query.Object,
            new NullSystemicRootCauseRemediationPortfolioBindingSource(),
            Mock.Of<ArchLucid.Persistence.Interfaces.IRunRepository>(),
            Mock.Of<ArchLucid.Persistence.InfraEvidence.IOperationalSecurityFindingRepository>(),
            Mock.Of<ArchLucid.Persistence.InfraEvidence.IRemediationPatternMatchRepository>(),
            Mock.Of<ArchLucid.Core.Scoping.IScopeContextProvider>(),
            new NullSystemicRemediationReviewedCaptureSpoolSource());
    }
}