using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.ArchitectureIntelligence.Stages;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

using Moq;

using Xunit;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GoldenTargetTopologyDraftStageTests
{
    [Theory]
    [InlineData(false, true, false, true, "GoldenCohort_gc-001", CloudProvider.Azure)]
    [InlineData(true, false, false, true, "GoldenCohort_gc-001", CloudProvider.Azure)]
    [InlineData(true, true, true, true, "GoldenCohort_gc-001", CloudProvider.Azure)]
    [InlineData(true, true, false, false, "GoldenCohort_gc-001", CloudProvider.Azure)]
    [InlineData(true, true, false, true, "OrdinaryReview", CloudProvider.Azure)]
    [InlineData(true, true, false, true, "GoldenCohort_gc-001", CloudProvider.Aws)]
    public async Task Ineligible_review_does_not_call_the_model(
        bool enabled, bool framed, bool authored, bool inline, string project, CloudProvider cloud)
    {
        var (stage, context, client) = Arrange(enabled, framed, authored, inline, project, cloud);

        await stage.ExecuteAsync(context, CancellationToken.None);

        client.VerifyNoOtherCalls();
        Assert.Equal(authored ? 2 : 1, context.Model.Elements.Count);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("not JSON")]
    [InlineData("""{"appPlatform":"Azure App Service","datastorePlatform":"Redis"}""")]
    [InlineData("""{"appPlatform":"server:/inventory/id","datastorePlatform":"Azure SQL"}""")]
    public async Task Incomplete_or_unsupported_output_cannot_add_topology(string response)
    {
        var (stage, context, client) = Arrange();
        StubResponse(client, response);

        await stage.ExecuteAsync(context, CancellationToken.None);

        Assert.Single(context.Model.Elements);
    }

    [Theory]
    [InlineData("Azure App Service")]
    [InlineData("Azure Container Apps")]
    public async Task Chosen_platforms_enter_as_unverified_target_proposals(string appPlatform)
    {
        var (stage, context, client) = Arrange();
        StubResponse(client, System.Text.Json.JsonSerializer.Serialize(new
        {
            appPlatform,
            datastorePlatform = "Azure SQL",
        }));

        await stage.ExecuteAsync(context, CancellationToken.None);

        var proposed = context.Model.Elements.Skip(1).ToArray();
        Assert.Equal(new[] { appPlatform, "Azure SQL" }, proposed.Select(element => element.Name));
        Assert.All(proposed, element =>
        {
            Assert.Equal(ArchitectureLifecycleScope.TargetState, element.LifecycleScope);
            Assert.Equal(ClaimOrigin.SystemProposed, element.Provenance.Origin);
            Assert.Equal(SupportStatus.NotYetEvaluated, element.Provenance.SupportStatus);
            Assert.Null(element.Provenance.SourceArtifactId);
        });
    }

    [Fact]
    public async Task Declared_golden_capabilities_project_without_calling_the_model()
    {
        var (stage, context, client) = Arrange(enabled: false, framed: false);
        context.Model.Elements.Clear();
        context.Model.Elements.Add(Requirement("App Service or Container Apps"));
        context.Model.Elements.Add(Requirement("Azure SQL"));

        await stage.ExecuteAsync(context, CancellationToken.None);

        client.VerifyNoOtherCalls();
        Assert.Equal(
            ["App Service or Container Apps", "Azure SQL", "Azure App Service", "Azure SQL"],
            context.Model.Elements.Select(element => element.Name).ToArray());
        Assert.All(context.Model.Elements.Skip(2), element =>
        {
            Assert.Equal(ArchitectureLifecycleScope.TargetState, element.LifecycleScope);
            Assert.Equal(SupportStatus.NotYetEvaluated, element.Provenance.SupportStatus);
            Assert.Contains("Not observed inventory", element.Provenance.Notes, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("OrdinaryReview", CloudProvider.Azure)]
    [InlineData("GoldenCohort_gc-001", CloudProvider.Aws)]
    public async Task Declared_capabilities_do_not_project_outside_an_azure_golden_review(
        string project, CloudProvider cloud)
    {
        var (stage, context, client) = Arrange(enabled: false, framed: false, project: project, cloud: cloud);
        context.Model.Elements.Clear();
        context.Model.Elements.Add(Requirement("App Service or Container Apps"));
        context.Model.Elements.Add(Requirement("Azure SQL"));

        await stage.ExecuteAsync(context, CancellationToken.None);

        client.VerifyNoOtherCalls();
        Assert.Equal(2, context.Model.Elements.Count);
    }

    [Fact]
    public async Task Existing_target_topology_blocks_the_declared_capability_projection()
    {
        var (stage, context, client) = Arrange(enabled: false, framed: false, authored: true);
        context.Model.Elements.Insert(0, Requirement("App Service or Container Apps"));
        context.Model.Elements.Insert(1, Requirement("Azure SQL"));

        await stage.ExecuteAsync(context, CancellationToken.None);

        client.VerifyNoOtherCalls();
        Assert.DoesNotContain(context.Model.Elements, element => element.Name == "Azure App Service");
    }

    private static ArchitectureModelElement Requirement(string name) => new()
    {
        Kind = ArchitectureElementKind.FunctionalRequirement,
        Name = name,
    };

    private static void StubResponse(Mock<IAgentCompletionClient> client, string response) =>
        client.Setup(item => item.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), 180, null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

    private static (GoldenTargetTopologyDraftStage Stage, ClosedLoopStageContext Context, Mock<IAgentCompletionClient> Client)
        Arrange(bool enabled = true, bool framed = true, bool authored = false, bool inline = true,
            string project = "GoldenCohort_gc-001", CloudProvider cloud = CloudProvider.Azure)
    {
        var options = new Mock<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>>();
        options.SetupGet(option => option.CurrentValue)
            .Returns(new ArchitectureIntelligencePipelineOptions { DraftGoldenTargetTopology = enabled });
        var requests = new Mock<IArchitectureRequestRepository>();
        requests.Setup(repo => repo.GetByIdAsync("golden-request", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureRequest { CloudProvider = cloud });
        var client = new Mock<IAgentCompletionClient>(MockBehavior.Strict);
        Guid runId = Guid.NewGuid();
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var context = new ClosedLoopStageContext
        {
            EffectiveRequest = new ClosedLoopReasoningRequest(),
            TenantId = scope.TenantId.ToString("D"),
            RunId = runId.ToString("N"),
            Budget = ArchitectureIntelligenceBudgetDecision.Permit(new ArchitectureIntelligenceBudgetEstimate()),
            AuthorityModelTarget = new AuthorityClosedLoopModelTarget(scope,
                new RunRecord { RunId = runId, ProjectId = project, ArchitectureRequestId = "golden-request" },
                Mock.Of<IArchLucidUnitOfWork>(), inline),
            Interview = new ProgressiveInterviewState { IsFramingComplete = framed },
            Model = new ArchitectureKnowledgeModel
            {
                Elements = [new ArchitectureModelElement
                {
                    Kind = ArchitectureElementKind.FunctionalRequirement,
                    Name = "A managed web app with SQL",
                }],
            },
        };

        if (authored)
            context.Model.Elements.Add(new ArchitectureModelElement
            {
                Kind = ArchitectureElementKind.Component,
                LifecycleScope = ArchitectureLifecycleScope.TargetState,
                Name = "Authored Azure Container Apps",
            });

        return (new GoldenTargetTopologyDraftStage(options.Object, requests.Object, client.Object), context, client);
    }
}
