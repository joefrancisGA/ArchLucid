using ArchLucid.Application.Governance;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationListenerTests
{
    [Fact]
    public async Task Finding_touch_syncs_index_selects_and_runs_post_selection_handoff()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext scopeContext = ToScopeContext(scope);
        Guid riskExceptionId = Guid.NewGuid();
        TestListenerStack stack = CreateStack(scope, riskExceptionId, policyRevision: "policy-1");
        List<string> logLines = [];
        ConditionalRiskAcceptanceRevalidationListener sut =
            stack.CreateListener(new CapturingLogger<ConditionalRiskAcceptanceRevalidationListener>(logLines));

        await sut.NotifyFindingTouchesAsync(scopeContext, ["finding-a"]);

        logLines.Should().Contain(line =>
            line.Contains("FND-137 revalidation selection after finding touch", StringComparison.Ordinal));
        logLines.Should().Contain(line =>
            line.Contains("FND-137→138/139 handoff", StringComparison.Ordinal));
        stack.Repository.VerifyAll();
        stack.Reader.VerifyAll();
    }

    [Fact]
    public async Task Policy_pin_dedupes_unchanged_revision_without_second_selection()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext scopeContext = ToScopeContext(scope);
        Guid riskExceptionId = Guid.NewGuid();
        TestListenerStack stack = CreateStack(scope, riskExceptionId, policyRevision: "policy-old");
        stack.PolicyRevisionResolver
            .Setup(r => r.ResolveAsync(scopeContext, It.IsAny<CancellationToken>()))
            .ReturnsAsync("policy-new");

        List<string> logLines = [];
        ConditionalRiskAcceptanceRevalidationListener sut =
            stack.CreateListener(new CapturingLogger<ConditionalRiskAcceptanceRevalidationListener>(logLines));

        await sut.NotifyPolicyPinsChangedAsync(scopeContext);
        await sut.NotifyPolicyPinsChangedAsync(scopeContext);

        logLines.Count(line =>
                line.Contains("FND-137 revalidation selection after policy pin", StringComparison.Ordinal))
            .Should()
            .Be(1);
    }

    [Fact]
    public async Task Clock_checkpoint_clears_inventory_context_and_selects_expired_bindings()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext scopeContext = ToScopeContext(scope);
        Guid riskExceptionId = Guid.NewGuid();
        DateTimeOffset expired = DateTimeOffset.UtcNow.AddHours(-1);
        TestListenerStack stack = CreateStack(scope, riskExceptionId, policyRevision: "policy-1", expiresUtc: expired);
        List<string> logLines = [];
        ConditionalRiskAcceptanceRevalidationListener sut =
            stack.CreateListener(new CapturingLogger<ConditionalRiskAcceptanceRevalidationListener>(logLines));

        await sut.NotifyClockCheckpointAsync(scopeContext);

        logLines.Should().Contain(line =>
            line.Contains("FND-137 revalidation selection after clock checkpoint", StringComparison.Ordinal));
    }

    private static TestListenerStack CreateStack(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string policyRevision,
        DateTimeOffset? expiresUtc = null)
    {
        DateTimeOffset expiry = expiresUtc ?? DateTimeOffset.UtcNow.AddDays(7);

        RiskExceptionRecord record = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RiskExceptionId = riskExceptionId,
            FindingId = "finding-a",
            OwnerUserId = "owner",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = expiry,
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
        };

        RiskExceptionConditionalApprovalBasis basis = new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            RiskExceptionId: riskExceptionId,
            TenantId: scope.TenantId,
            WorkspaceId: scope.WorkspaceId,
            ProjectId: scope.ProjectId,
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: expiry,
            PolicyRevision: policyRevision,
            PolicyLimitReference: "rule:waiver-maximum",
            BusinessJustification: "why",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: "edge-a",
            AssetCriticality: "tier-1",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: new string('a', 64),
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository
            .Setup(row => row.ListActiveForTenantAsync(scope.TenantId, scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([record]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader
            .Setup(row => row.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        Mock<IConditionalRiskAcceptanceCurrentPolicyRevisionResolver> policyResolver = new(MockBehavior.Strict);
        policyResolver
            .Setup(r => r.ResolveAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(policyRevision);

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();
        ConditionalRiskAcceptanceRevalidationIndexSynchronizer synchronizer =
            new(repository.Object, reader.Object, indexStore);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            indexStore,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator postSelection = new(
            indexStore,
            reader.Object,
            new ConditionalRiskAcceptanceObservedEvidenceProducer(),
            new ConditionalRiskAcceptanceRevalidationInventoryContext(),
            TimeProvider.System);

        OperationalDependencyGraphQuery graphQuery = new(
            Mock.Of<IRunRepository>(),
            Mock.Of<IGraphSnapshotRepository>(),
            Mock.Of<IAzureInventorySnapshotRepository>());

        return new TestListenerStack(
            repository,
            reader,
            policyResolver,
            synchronizer,
            coordinator,
            postSelection,
            graphQuery);
    }

    private static ScopeContext ToScopeContext(ProjectScopeKey scope) =>
        new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

    private sealed record TestListenerStack(
        Mock<IRiskExceptionRepository> Repository,
        Mock<IRiskExceptionConditionalApprovalReader> Reader,
        Mock<IConditionalRiskAcceptanceCurrentPolicyRevisionResolver> PolicyRevisionResolver,
        ConditionalRiskAcceptanceRevalidationIndexSynchronizer Synchronizer,
        ConditionalRiskAcceptanceRevalidationCoordinator Coordinator,
        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator PostSelection,
        OperationalDependencyGraphQuery GraphQuery)
    {
        public ConditionalRiskAcceptanceRevalidationListener CreateListener(
            ILogger<ConditionalRiskAcceptanceRevalidationListener> logger) =>
            new(
                Coordinator,
                Synchronizer,
                PostSelection,
                new ConditionalRiskAcceptanceRevalidationPolicyPinState(),
                new ConditionalRiskAcceptanceRevalidationInventoryContext(),
                GraphQuery,
                PolicyRevisionResolver.Object,
                TimeProvider.System,
                logger);
    }

    private sealed class CapturingLogger<T>(List<string> lines) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lines.Add(formatter(state, exception));
        }
    }
}