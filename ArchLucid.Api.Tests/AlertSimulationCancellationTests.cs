using ArchLucid.Api.Controllers.Alerts;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Alerts.Simulation;
using ArchLucid.Core.Alerts.Simulation;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
public sealed class AlertSimulationCancellationTests
{
    [Fact]
    public async Task Canceled_simulation_propagates_the_caller_token_and_does_not_audit_success()
    {
        using CancellationTokenSource caller = new();
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        AlertSimulationController controller = Create(caller.Token, () =>
        {
            caller.Cancel();
            return Task.FromCanceled<RuleSimulationResult>(caller.Token);
        }, audit.Object);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => controller.Simulate(NewRule(), caller.Token));

        Assert.Equal(caller.Token, error.CancellationToken);
        audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Invalid_simulation_with_active_request_still_returns_bad_request()
    {
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        AlertSimulationController controller = Create(CancellationToken.None,
            () => Task.FromException<RuleSimulationResult>(new ArgumentException("invalid rule")),
            audit.Object);

        IActionResult result = await controller.Simulate(NewRule(), CancellationToken.None);
        ObjectResult problemResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problemResult.StatusCode);
        audit.VerifyNoOtherCalls();
    }

    private static RuleSimulationRequest NewRule() =>
        new() { RuleKind = "Simple", SimpleRule = new AlertRule { Name = "example" } };

    private static AlertSimulationController Create(
        CancellationToken token, Func<Task<RuleSimulationResult>> result, IAuditService audit)
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);
        Mock<IRuleSimulationService> simulation = new(MockBehavior.Strict);
        simulation.Setup(x => x.SimulateAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                It.IsAny<RuleSimulationRequest>(), token))
            .Returns(result);

        return new(scopeProvider.Object, simulation.Object, audit, NullLogger<AlertSimulationController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() },
        };
    }
}
