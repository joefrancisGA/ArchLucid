using System.Security.Claims;
using System.Text.Json;

using ArchLucid.Api.Controllers.Admin;
using ArchLucid.Contracts.Trust;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SecurityTrustPublicationControllerTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static SecurityTrustPublicationController CreateController(
        IAuditService auditService,
        IScopeContextProvider? scopeProvider = null)
    {
        IScopeContextProvider resolvedScopeProvider = scopeProvider ?? CreateDefaultScopeProvider();

        DefaultHttpContext http = new()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, "admin-publisher-id"),
                    new Claim(ClaimTypes.Name, "admin-publisher"),
                ],
                "Bearer")),
        };

        return new SecurityTrustPublicationController(
            auditService,
            resolvedScopeProvider,
            NullLogger<SecurityTrustPublicationController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };
    }

    private static IScopeContextProvider CreateDefaultScopeProvider()
    {
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        return scopes.Object;
    }

    [Fact]
    public async Task PublishAsync_returns_bad_request_when_assessor_display_name_contains_invalid_surrogate()
    {
        Mock<IAuditService> auditService = new(MockBehavior.Strict);

        SecurityTrustPublicationController controller = CreateController(auditService.Object);

        SecurityAssessmentPublicationRequest body = new()
        {
            AssessmentCode = "2026-Q2",
            SummaryReference = "docs/trust/2026-q2-summary.md",
            AssessorDisplayName = "Assessor \uD800",
        };

        IActionResult action = await controller.PublishAsync(body, CancellationToken.None);

        ObjectResult bad = action.Should().BeOfType<ObjectResult>().Subject;
        bad.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        auditService.Verify(
            s => s.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("11/27/2026")]
    [InlineData("2026/11/27")]
    [InlineData("2026-02-29")]
    public async Task PublishAsync_rejects_noncanonical_or_invalid_calendar_date(string publishedOn)
    {
        Mock<IAuditService> auditService = new();
        SecurityTrustPublicationController controller = CreateController(auditService.Object);

        SecurityAssessmentPublicationRequest body = new()
        {
            AssessmentCode = "2026-Q2",
            SummaryReference = "docs/trust/2026-q2-summary.md",
            PublishedOn = publishedOn,
        };

        IActionResult action = await controller.PublishAsync(body, CancellationToken.None);

        ObjectResult bad = action.Should().BeOfType<ObjectResult>().Subject;
        bad.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        bad.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Which.Detail.Should()
            .Be("PublishedOn must be a calendar date (YYYY-MM-DD).");
        auditService.Verify(
            s => s.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("2024-02-29", "2024-02-29")]
    [InlineData("  2026-11-27  ", "2026-11-27")]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    public async Task PublishAsync_audits_only_canonical_or_absent_calendar_date(string? publishedOn, string? expected)
    {
        Mock<IAuditService> auditService = new(MockBehavior.Strict);
        AuditEvent? recorded = null;
        auditService.Setup(s => s.LogAsync(It.IsAny<AuditEvent>(), CancellationToken.None))
            .Callback<AuditEvent, CancellationToken>((auditEvent, _) => recorded = auditEvent)
            .Returns(Task.CompletedTask);
        SecurityTrustPublicationController controller = CreateController(auditService.Object);
        SecurityAssessmentPublicationRequest body = new()
        {
            AssessmentCode = "2026-Q2",
            SummaryReference = "docs/trust/2026-q2-summary.md",
            PublishedOn = publishedOn,
        };

        IActionResult action = await controller.PublishAsync(body, CancellationToken.None);

        action.Should().BeOfType<NoContentResult>();
        auditService.Verify(s => s.LogAsync(It.IsAny<AuditEvent>(), CancellationToken.None), Times.Once);
        recorded.Should().NotBeNull();
        recorded!.EventType.Should().Be(AuditEventTypes.SecurityAssessmentPublished);
        recorded.TenantId.Should().Be(TestScope.TenantId);
        recorded.WorkspaceId.Should().Be(TestScope.WorkspaceId);
        recorded.ProjectId.Should().Be(TestScope.ProjectId);
        recorded.ActorUserId.Should().Be("admin-publisher-id");
        recorded.ActorUserName.Should().Be("admin-publisher");
        recorded.ExplicitActor.Should().BeTrue();
        using JsonDocument payload = JsonDocument.Parse(recorded.DataJson);
        payload.RootElement.GetProperty("publishedOn").GetString().Should().Be(expected);
    }

    [Fact]
    public async Task PublishAsync_fails_closed_when_durable_audit_write_exhausted()
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(s => s.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit down"));

        SecurityTrustPublicationController controller = CreateController(auditService.Object);
        SecurityAssessmentPublicationRequest body = new()
        {
            AssessmentCode = "2026-Q2",
            SummaryReference = "docs/trust/2026-q2-summary.md",
        };

        Func<Task> act = () => controller.PublishAsync(body, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
    }
}
