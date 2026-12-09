using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Moq;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Tests.Governance.ConditionalRiskAcceptanceSuppression;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceDispositionSuppressionTests
{
    [Fact]
    public async Task Resolver_returns_suppressed_when_lifecycle_snapshot_is_marked_suppressed()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        string findingId = "finding-a";

        Mock<IRiskExceptionRepository> riskExceptions = new(MockBehavior.Strict);
        riskExceptions
            .Setup(r => r.GetActiveForScopeFindingAsync(
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                findingId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RiskExceptionRecord
            {
                RiskExceptionId = riskExceptionId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                FindingId = findingId,
                OwnerUserId = "owner",
                CreatedByUserId = "creator",
                CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(5),
                Status = RiskExceptionStatus.Active,
            });

        Mock<IConditionalRiskAcceptanceLifecycleStore> lifecycleStore = new(MockBehavior.Strict);
        lifecycleStore
            .Setup(s => s.ReadSnapshotAsync(scope, riskExceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalRiskAcceptanceLifecycleSnapshot
            {
                RiskExceptionId = riskExceptionId,
                FindingId = findingId,
                Outcome = ConditionalRiskAcceptanceLifecycleWireOutcome.Covered,
                FindingSuppressed = true,
                EvaluatedAtUtc = DateTimeOffset.UtcNow,
                ApprovalRevision = 1,
            });

        ConditionalRiskAcceptanceFindingDispositionSuppressionResolver resolver = new(
            riskExceptions.Object,
            lifecycleStore.Object,
            TimeProvider.System);

        ConditionalRiskAcceptanceFindingSuppressionState state =
            await resolver.ResolveAsync(scope, findingId);

        state.IsSuppressed.Should().BeTrue();
        state.RiskExceptionId.Should().Be(riskExceptionId);
        state.Outcome.Should().Be(ConditionalRiskAcceptanceLifecycleWireOutcome.Covered);
    }

    [Fact]
    public void Guard_blocks_deferred_disposition_when_suppressed()
    {
        ConditionalRiskAcceptanceFindingSuppressionState state = new(
            true,
            Guid.NewGuid(),
            ConditionalRiskAcceptanceLifecycleWireOutcome.Covered);

        Action act = () =>
            ConditionalRiskAcceptanceDispositionSuppressionGuard.EnsureDispositionAllowed(
                state,
                Disposition.Deferred);

        act.Should().Throw<ArgumentException>().WithMessage("*conditional risk acceptance*");
    }

    [Fact]
    public void Guard_allows_remediated_when_suppressed()
    {
        ConditionalRiskAcceptanceFindingSuppressionState state = new(
            true,
            Guid.NewGuid(),
            ConditionalRiskAcceptanceLifecycleWireOutcome.Covered);

        Action act = () =>
            ConditionalRiskAcceptanceDispositionSuppressionGuard.EnsureDispositionAllowed(
                state,
                Disposition.Remediated);

        act.Should().NotThrow();
    }

    [Fact]
    public void Pre_finalize_counter_excludes_suppressed_findings()
    {
        Finding finding = new() { FindingId = "f-1", Severity = FindingSeverity.Critical };
        Dictionary<string, Disposition> dispositions = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> suppressed = new(StringComparer.OrdinalIgnoreCase) { "f-1" };

        PreFinalizeActiveFindingCounter.IsActiveForChecklist(
                finding,
                FindingSeverity.Critical,
                dispositions,
                suppressed)
            .Should().BeFalse();
    }
}