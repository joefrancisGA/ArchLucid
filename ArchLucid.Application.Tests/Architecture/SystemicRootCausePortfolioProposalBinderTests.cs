using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCausePortfolioProposalBinderTests
{
    [Fact]
    public void Bind_emits_cause_and_layer_actions_with_evidence()
    {
        SystemicRootCauseCandidateResponse candidates = new()
        {
            AdvisoryTerraformInventorySnapshotId = Guid.NewGuid(),
            Candidates =
            [
                new SystemicRootCauseCandidate
                {
                    CandidateId = "cand-1",
                    AttributionStatus = SystemicRootCauseAttributionStatus.Confirmed,
                    CorrelatedFindingIds = ["finding-arch"],
                    CorrelatedAttackPathIds = ["path-1"],
                    CorrelatedCutPointIds = ["cut-1"],
                    SharedModuleReferenceId = "module.shared",
                },
            ],
        };

        Guid operationalId = Guid.NewGuid();
        Dictionary<string, Guid> map = new(StringComparer.Ordinal) { ["finding-arch"] = operationalId };
        Core.Scoping.ProjectScopeKey scope = Core.Scoping.ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        SystemicRootCausePortfolioProposalBinding binding =
            SystemicRootCausePortfolioProposalBinder.Bind(candidates, scope, map);

        binding.Causes.Should().ContainSingle();
        binding.Causes[0].OperationalFindingIds.Should().ContainSingle(operationalId.ToString("D"));
        binding.Actions.Should().HaveCount(2);
        binding.Actions.Should().Contain(row => row.ActionKind == RemediationCausalLayerKind.SharedModule);
        binding.Actions.Should().Contain(row => row.ActionKind == RemediationCausalLayerKind.Resource);
        binding.BindingGaps.Should().BeEmpty();
    }
}