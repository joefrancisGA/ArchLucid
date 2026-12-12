using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityRunDetailReadServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task GetBuyerSummaryRunDetailAsync_returns_null_when_projection_missing()
    {
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(s => s.GetCurrentScope()).Returns(Scope);

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailForBuyerSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);

        AuthorityRunDetailReadService sut = BuildSut(scopes.Object, query.Object);

        RunDetailDto? result = await sut.GetBuyerSummaryRunDetailAsync(RunId, CancellationToken.None);

        result.Should().BeNull();
        query.VerifyAll();
    }

    [Fact]
    public async Task GetBuyerSummaryRunDetailAsync_hydrates_flavor_and_enriches()
    {
        RunDetailDto detail = new()
        {
            Run = new RunRecord { RunId = RunId, RealModeFellBackToSimulator = true },
        };

        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(s => s.GetCurrentScope()).Returns(Scope);

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailForBuyerSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        Mock<IAuthorityRunDetailOperatorEnricher> enricher = new(MockBehavior.Strict);
        enricher.Setup(e => e.EnrichBuyerSummaryAsync(detail, "Simulator", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IEffectiveAgentExecutionModeAccessor> executionMode = new(MockBehavior.Strict);
        executionMode.Setup(m => m.GetEffectiveMode()).Returns("Simulator");

        AuthorityRunDetailReadService sut = BuildSut(
            scopes.Object,
            query.Object,
            enricher.Object,
            executionMode.Object);

        RunDetailDto? result = await sut.GetBuyerSummaryRunDetailAsync(RunId, CancellationToken.None);

        result.Should().BeSameAs(detail);
        result!.ExecutionFlavorBuyerSummary.Should().NotBeNull();
        enricher.VerifyAll();
    }

    [Fact]
    public async Task GetBuyerSummaryResponseAsync_returns_null_when_projection_missing()
    {
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(s => s.GetCurrentScope()).Returns(Scope);

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailForBuyerSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);

        AuthorityRunDetailReadService sut = BuildSut(scopes.Object, query.Object);

        BuyerRunDetailSummaryDto? result = await sut.GetBuyerSummaryResponseAsync(RunId, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public void MapBuyerSummaryResponse_uses_default_deny_mapper()
    {
        RunDetailDto detail = new() { Run = new RunRecord { RunId = RunId, ProjectId = "p" } };
        AuthorityRunDetailReadService sut = BuildSut();

        BuyerRunDetailSummaryDto mapped = sut.MapBuyerSummaryResponse(detail);

        mapped.Run.RunId.Should().Be(RunId);
        mapped.Run.ProjectId.Should().Be("p");
    }

    [Fact]
    public async Task EnrichBuyerSummaryAsync_swallows_enricher_failures()
    {
        RunDetailDto detail = new() { Run = new RunRecord { RunId = RunId } };

        Mock<IAuthorityRunDetailOperatorEnricher> enricher = new(MockBehavior.Strict);
        enricher.Setup(e => e.EnrichBuyerSummaryAsync(detail, "Real", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("enrich failed"));

        Mock<IEffectiveAgentExecutionModeAccessor> executionMode = new(MockBehavior.Strict);
        executionMode.Setup(m => m.GetEffectiveMode()).Returns("Real");

        AuthorityRunDetailReadService sut = BuildSut(
            enricher: enricher.Object,
            executionMode: executionMode.Object);

        Func<Task> act = () => sut.EnrichBuyerSummaryAsync(detail, CancellationToken.None);

        await act.Should().NotThrowAsync();
        detail.ExecutionFlavorBuyerSummary.Should().NotBeNull();
    }

    private static AuthorityRunDetailReadService BuildSut(
        IScopeContextProvider? scopes = null,
        IAuthorityQueryService? query = null,
        IAuthorityRunDetailOperatorEnricher? enricher = null,
        IEffectiveAgentExecutionModeAccessor? executionMode = null)
    {
        return new AuthorityRunDetailReadService(
            scopes ?? Mock.Of<IScopeContextProvider>(),
            query ?? Mock.Of<IAuthorityQueryService>(),
            enricher ?? Mock.Of<IAuthorityRunDetailOperatorEnricher>(),
            executionMode ?? Mock.Of<IEffectiveAgentExecutionModeAccessor>(),
            Mock.Of<ILogger<AuthorityRunDetailReadService>>());
    }
}