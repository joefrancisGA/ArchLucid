using ArchLucid.Core.Alerts;
using ArchLucid.Decisioning.Alerts.Composite;
using ArchLucid.Decisioning.Alerts.Simulation;
using ArchLucid.Persistence.Alerts.Simulation;

using FluentAssertions;

using Moq;

namespace ArchLucid.Decisioning.Tests;

/// <summary>
/// Tests for Rule Simulation Service.
/// </summary>

[Trait("Category", "Unit")]
public sealed class RuleSimulationServiceTests
{
    [Fact]
    public async Task CompareCandidatesAsync_UsesInitialRunWindowForBothCandidates()
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        AlertEvaluationContext initialRun = new() { RunId = Guid.NewGuid() };
        AlertEvaluationContext laterRun = new() { RunId = Guid.NewGuid() };
        Mock<IAlertSimulationContextProvider> provider = new();
        provider.SetupSequence(x => x.GetContextsAsync(
                tenantId, workspaceId, projectId, null, null, 1, "test", CancellationToken.None))
            .ReturnsAsync([initialRun])
            .ReturnsAsync([laterRun]);
        Mock<IAlertEvaluator> evaluator = new(MockBehavior.Strict);
        evaluator.Setup(x => x.Evaluate(
                It.Is<IReadOnlyList<AlertRule>>(rules => rules.Count == 1 && rules[0].Name == "A"),
                It.Is<AlertEvaluationContext>(ctx => ctx.RunId == initialRun.RunId)))
            .Returns(Array.Empty<AlertRecord>());
        evaluator.Setup(x => x.Evaluate(
                It.Is<IReadOnlyList<AlertRule>>(rules => rules.Count == 1 && rules[0].Name == "B"),
                It.Is<AlertEvaluationContext>(ctx => ctx.RunId == initialRun.RunId)))
            .Returns([new AlertRecord { Title = "Matched candidate B" }]);
        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleCandidateComparisonRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            CandidateASimpleRule = new AlertRule { Name = "A" },
            CandidateBSimpleRule = new AlertRule { Name = "B" },
            RecentRunCount = 1,
            RunProjectSlug = "test",
        };

        RuleCandidateComparisonResult result = await sut.CompareCandidatesAsync(
            tenantId, workspaceId, projectId, request, CancellationToken.None);

        result.CandidateA.Outcomes.Should().ContainSingle().Which.RunId.Should().Be(initialRun.RunId);
        result.CandidateB.Outcomes.Should().ContainSingle().Which.RunId.Should().Be(initialRun.RunId);
        result.CandidateA.WouldCreateCount.Should().Be(0);
        result.CandidateB.WouldCreateCount.Should().Be(1);
        result.CandidateB.Outcomes.Should().ContainSingle().Which.Title.Should().Be("Matched candidate B");
        provider.Verify(x => x.GetContextsAsync(
            tenantId, workspaceId, projectId, null, null, 1, "test", CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SimulateAsync_WhenUseHistoricalWindowFalseAndNoRunId_ReturnsZeroEvaluationsWithNote()
    {
        RuleSimulationService sut = CreateSut(
            Mock.Of<IAlertEvaluator>(),
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            Mock.Of<IAlertSimulationContextProvider>());

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = new AlertRule { Name = "r" },
            UseHistoricalWindow = false,
            RunId = null,
        };

        RuleSimulationResult result = await sut.SimulateAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request, CancellationToken.None);

        result.EvaluatedRunCount.Should().Be(0);
        result.SummaryNotes.Should().ContainSingle(n => n.Contains("UseHistoricalWindow", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SimulateAsync_WhenUseHistoricalWindowFalseButRunIdProvided_StillEvaluatesContexts()
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        AlertEvaluationContext context = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            RunId = runId,
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    tenantId,
                    workspaceId,
                    projectId,
                    runId,
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        Mock<IAlertEvaluator> evaluator = new();
        evaluator
            .Setup(x => x.Evaluate(It.IsAny<IReadOnlyList<AlertRule>>(), It.IsAny<AlertEvaluationContext>()))
            .Returns(Array.Empty<AlertRecord>());

        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = new AlertRule { Name = "r" },
            UseHistoricalWindow = false,
            RunId = runId,
        };

        RuleSimulationResult result = await sut.SimulateAsync(tenantId, workspaceId, projectId, request, CancellationToken.None);

        result.EvaluatedRunCount.Should().Be(1);
        provider.Verify(
            x => x.GetContextsAsync(
                tenantId,
                workspaceId,
                projectId,
                runId,
                It.IsAny<Guid?>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SimulateAsync_WhenNoContexts_AddsNoRunsNote()
    {
        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        RuleSimulationService sut = CreateSut(
            Mock.Of<IAlertEvaluator>(),
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = new AlertRule { Name = "r" },
            RecentRunCount = 3,
        };

        RuleSimulationResult result = await sut.SimulateAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request, CancellationToken.None);

        result.EvaluatedRunCount.Should().Be(0);
        result.SummaryNotes.Should().Contain(n => n.Contains("No evaluation contexts", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SimulateAsync_WhenFewerContextsThanRequested_StillReportsEvaluatedCountOnly()
    {
        Guid runId = Guid.NewGuid();
        AlertEvaluationContext context = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = runId,
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        Mock<IAlertEvaluator> evaluator = new();
        evaluator
            .Setup(x => x.Evaluate(It.IsAny<IReadOnlyList<AlertRule>>(), It.IsAny<AlertEvaluationContext>()))
            .Returns(Array.Empty<AlertRecord>());

        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = new AlertRule { Name = "r" },
            RecentRunCount = 5,
        };

        RuleSimulationResult result = await sut.SimulateAsync(
            context.TenantId,
            context.WorkspaceId,
            context.ProjectId,
            request,
            CancellationToken.None);

        result.EvaluatedRunCount.Should().Be(1);
        result.SummaryNotes.Should().Contain(n => n.Contains("Evaluated 1 run context", StringComparison.OrdinalIgnoreCase));
        result.SummaryNotes.Should().NotContain(n => n.Contains("skipped", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SimulateAsync_SimpleRule_WhenEvaluatorReturnsAlerts_AddsMatchedOutcomes()
    {
        Guid runId = Guid.NewGuid();
        AlertEvaluationContext context = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = runId,
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        AlertRule template = new()
        {
            Name = "Cost spike",
            Severity = AlertSeverity.Warning,
            TenantId = context.TenantId,
            WorkspaceId = context.WorkspaceId,
            ProjectId = context.ProjectId,
        };

        AlertRecord generated = new()
        {
            Title = "Fired",
            Severity = AlertSeverity.Critical,
            Description = "d",
            DeduplicationKey = "k1",
        };

        Mock<IAlertEvaluator> evaluator = new();
        evaluator
            .Setup(x => x.Evaluate(It.IsAny<IReadOnlyList<AlertRule>>(), It.IsAny<AlertEvaluationContext>()))
            .Returns([generated]);

        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = template,
            RecentRunCount = 1,
        };

        RuleSimulationResult result = await sut.SimulateAsync(context.TenantId, context.WorkspaceId, context.ProjectId, request, CancellationToken.None);

        result.MatchedCount.Should().Be(1);
        result.Outcomes.Should().ContainSingle(o => o.RuleMatched && o.WouldCreateAlert && o.Title == "Fired");
    }

    [Fact]
    public async Task SimulateAsync_CompositeRule_WhenMatched_UsesSuppressionPolicyDecision()
    {
        Guid runId = Guid.NewGuid();
        AlertEvaluationContext context = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = runId,
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        CompositeAlertRule compositeTemplate = new()
        {
            Name = "Composite",
            Severity = AlertSeverity.Warning,
            TenantId = context.TenantId,
            WorkspaceId = context.WorkspaceId,
            ProjectId = context.ProjectId,
            Conditions = [],
        };

        AlertMetricSnapshot snapshot = new();

        Mock<IAlertMetricSnapshotBuilder> metrics = new();
        metrics.Setup(x => x.Build(context)).Returns(snapshot);

        Mock<ICompositeAlertRuleEvaluator> compositeEval = new();
        compositeEval.Setup(x => x.Evaluate(It.IsAny<CompositeAlertRule>(), snapshot)).Returns(true);

        Mock<IAlertSuppressionPolicy> suppression = new();
        suppression
            .Setup(x => x.DecideAsync(It.IsAny<CompositeAlertRule>(), context, snapshot, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new AlertSuppressionDecision
                {
                    ShouldCreateAlert = false,
                    Reason = "deduped",
                    DeduplicationKey = "dk",
                });

        RuleSimulationService sut = CreateSut(
            Mock.Of<IAlertEvaluator>(),
            metrics.Object,
            compositeEval.Object,
            suppression.Object,
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Composite,
            CompositeRule = compositeTemplate,
            RecentRunCount = 1,
        };

        RuleSimulationResult result = await sut.SimulateAsync(context.TenantId, context.WorkspaceId, context.ProjectId, request, CancellationToken.None);

        result.WouldSuppressCount.Should().Be(1);
        result.Outcomes.Should().ContainSingle(o => o.RuleMatched && !o.WouldCreateAlert && o.SuppressionReason == "deduped");
    }

    [Fact]
    public async Task SimulateAsync_SimpleRule_DoesNotInvokeSuppressionPolicy_WhenCompositeRuleAlsoPresentOnRequest()
    {
        AlertEvaluationContext context = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        Mock<IAlertEvaluator> evaluator = new();
        evaluator
            .Setup(x => x.Evaluate(It.IsAny<IReadOnlyList<AlertRule>>(), It.IsAny<AlertEvaluationContext>()))
            .Returns(Array.Empty<AlertRecord>());

        Mock<IAlertSuppressionPolicy> suppression = new();

        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            Mock.Of<ICompositeAlertRuleEvaluator>(),
            suppression.Object,
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Simple,
            SimpleRule = new AlertRule { Name = "simple-only" },
            CompositeRule = new CompositeAlertRule
            {
                Name = "unused-composite",
                Severity = AlertSeverity.Warning,
                TenantId = context.TenantId,
                WorkspaceId = context.WorkspaceId,
                ProjectId = context.ProjectId,
                Conditions = [],
            },
            RecentRunCount = 1,
        };

        await sut.SimulateAsync(context.TenantId, context.WorkspaceId, context.ProjectId, request, CancellationToken.None);

        suppression.Verify(
            x => x.DecideAsync(
                It.IsAny<CompositeAlertRule>(),
                It.IsAny<AlertEvaluationContext>(),
                It.IsAny<AlertMetricSnapshot>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SimulateAsync_CompositeRule_DoesNotInvokeSimpleEvaluator_WhenSimpleRuleAlsoPresentOnRequest()
    {
        AlertEvaluationContext context = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
        };

        Mock<IAlertSimulationContextProvider> provider = new();
        provider
            .Setup(
                x => x.GetContextsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync([context]);

        Mock<IAlertEvaluator> evaluator = new();

        Mock<ICompositeAlertRuleEvaluator> compositeEval = new();
        compositeEval
            .Setup(x => x.Evaluate(It.IsAny<CompositeAlertRule>(), It.IsAny<AlertMetricSnapshot>()))
            .Returns(false);

        RuleSimulationService sut = CreateSut(
            evaluator.Object,
            Mock.Of<IAlertMetricSnapshotBuilder>(),
            compositeEval.Object,
            Mock.Of<IAlertSuppressionPolicy>(),
            provider.Object);

        RuleSimulationRequest request = new()
        {
            RuleKind = RuleKindConstants.Composite,
            CompositeRule = new CompositeAlertRule
            {
                Name = "composite-only",
                Severity = AlertSeverity.Warning,
                TenantId = context.TenantId,
                WorkspaceId = context.WorkspaceId,
                ProjectId = context.ProjectId,
                Conditions = [],
            },
            SimpleRule = new AlertRule { Name = "unused-simple" },
            RecentRunCount = 1,
        };

        await sut.SimulateAsync(context.TenantId, context.WorkspaceId, context.ProjectId, request, CancellationToken.None);

        evaluator.Verify(
            x => x.Evaluate(It.IsAny<IReadOnlyList<AlertRule>>(), It.IsAny<AlertEvaluationContext>()),
            Times.Never);
    }

    private static RuleSimulationService CreateSut(
        IAlertEvaluator alertEvaluator,
        IAlertMetricSnapshotBuilder metricSnapshotBuilder,
        ICompositeAlertRuleEvaluator compositeEvaluator,
        IAlertSuppressionPolicy suppressionPolicy,
        IAlertSimulationContextProvider contextProvider) =>
        new(alertEvaluator, metricSnapshotBuilder, compositeEvaluator, suppressionPolicy, contextProvider);
}
