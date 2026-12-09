using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRootCausePortfolioActionIdResolverTests
{
    [Fact]
    public async Task Enrich_resolves_stable_portfolio_action_id_from_active_match()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid findingId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();
        Guid patternId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();

        SystemicRootCausePortfolioProposalBinding binding = new()
        {
            Actions =
            [
                new SystemicRootCausePortfolioActionDraft
                {
                    ActionKind = RemediationCausalLayerKind.Resource,
                    LinkedLayerOptionId = "resource:cand:finding",
                    OperationalFindingIds = [findingId.ToString("D")],
                    BindingGaps = ["pattern_version_not_resolved"],
                },
            ],
        };

        Mock<IOperationalSecurityFindingRepository> findings = new();
        findings.Setup(repo => repo.TryGetByIdInScopeAsync(scope, findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSecurityFindingRecord
            {
                FindingId = findingId,
                CloudResourceId = resourceId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
            });

        Mock<IRemediationPatternMatchRepository> matches = new();
        matches.Setup(repo => repo.TryGetActiveMatchInScopeAsync(scope, findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RemediationPatternMatchResultRecord
            {
                MatchResultId = Guid.NewGuid(),
                FindingId = findingId,
                PatternId = patternId,
                VersionId = versionId,
                IsActive = true,
                MatchKind = RemediationPatternMatchKind.ExactMatch,
            });

        await SystemicRootCausePortfolioActionIdResolver.EnrichAsync(binding, scope, findings.Object, matches.Object, CancellationToken.None);

        string expected = RemediationPortfolioGraphBuilder.ComputeStablePortfolioActionId(
            scope,
            RemediationCausalLayerKind.Resource,
            resourceId,
            patternId,
            versionId);

        binding.Actions[0].ResolvedPortfolioActionIds.Should().ContainSingle(expected);
        binding.Actions[0].BindingGaps.Should().NotContain("pattern_version_not_resolved");
    }
}