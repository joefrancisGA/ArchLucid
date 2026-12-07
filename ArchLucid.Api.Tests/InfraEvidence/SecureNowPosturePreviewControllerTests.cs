using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SecureNowPosturePreviewControllerTests
{
    [Fact]
    public async Task Missing_subscription_does_not_read_any_scope()
    {
        using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        var result = await Controller(services).ReadPosturePreview(Guid.Empty, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task Unconfigured_storage_does_not_report_zero_exposure()
    {
        using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        Assert.IsType<NotFoundResult>(await Controller(services).ReadPosturePreview(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Empty_scoped_observation_history_returns_unknown_with_no_delta()
    {
        Guid subscription = Guid.NewGuid();
        var now = new DateTime(2026, 12, 5, 16, 0, 0, DateTimeKind.Utc);
        ScopeContext current = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var key = ProjectScopeKey.From(current);
        var scopes = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopes.Setup(item => item.GetCurrentScope()).Returns(current);
        var baseline = new Mock<IPostureBaselineHistory>(MockBehavior.Strict);
        baseline.Setup(item => item.ReadLatestAcceptanceAsync(key, subscription, now, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostureLedger.Accepted?)null);
        var ledger = new Mock<IPostureObservationLedger>(MockBehavior.Strict);
        ledger.Setup(item => item.ListAsync(key, subscription, now.AddDays(-90), now, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        using ServiceProvider services = new ServiceCollection().AddSingleton(
            new SecureNowPostureOverview(ledger.Object, baseline.Object, scopes.Object, new FakeTimeProvider(now)))
            .BuildServiceProvider();

        var result = Assert.IsType<OkObjectResult>(await Controller(services).ReadPosturePreview(subscription, CancellationToken.None));
        var view = Assert.IsType<SecureNowPostureOverview.View>(result.Value);
        Assert.Equal("unknown", view.Comparison);
        Assert.Null(view.BaselineDelta);
        Assert.Empty(view.CompleteObservations);
        baseline.VerifyAll();
        ledger.VerifyAll();
    }

    private static InfraEvidenceInventoryController Controller(ServiceProvider services) =>
        new(Mock.Of<IAzureInventoryBaselineService>(), Mock.Of<IAzureInventoryDriftClassificationService>(),
            Mock.Of<IAzureInventoryDriftApprovalService>(), Mock.Of<IAzureInventoryDiffNarrativeService>(),
            new Mock<IScopeContextProvider>(MockBehavior.Strict).Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
        };
}
