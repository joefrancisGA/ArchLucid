using System.Text.Json;

using ArchLucid.Application.Notifications.Email;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Notifications.Email;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.IntegrationOutbox;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Notifications;

[Trait("Category", "Unit")]
public sealed class TrialLifecycleEmailPublishingAuditDecoratorTests
{
    [Theory]
    [InlineData("[]", null)]
    [InlineData("null", null)]
    [InlineData("42", null)]
    [InlineData("{", null)]
    [InlineData("{}", null)]
    [InlineData("{\"targetTier\":\"Enterprise\"}", "Enterprise")]
    public async Task LogAsync_enqueues_converted_email_and_extracts_tier_when_available_otherwise_null(
        string dataJson,
        string? expectedTier)
    {
        AuditEvent auditEvent = new()
        {
            EventType = AuditEventTypes.TenantTrialConverted,
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            DataJson = dataJson,
        };
        Mock<IAuditRepository> audit = new();
        AuditService inner = new(
            audit.Object,
            new HttpContextAccessor(),
            Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == new ScopeContext()));
        Mock<IIntegrationEventOutboxRepository> outbox = new();
        Mock<IOptionsMonitor<IntegrationEventsOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new IntegrationEventsOptions { TransactionalOutboxEnabled = true });
        TrialLifecycleEmailPublishingAuditDecorator decorator = new(
            inner, outbox.Object, Mock.Of<IIntegrationEventPublisher>(), options.Object,
            NullLogger<TrialLifecycleEmailPublishingAuditDecorator>.Instance);

        await decorator.LogAsync(auditEvent, CancellationToken.None);

        audit.Verify(r => r.AppendAsync(auditEvent, CancellationToken.None, null, null), Times.Once);
        outbox.Verify(r => r.EnqueueAsync(
            auditEvent.RunId, IntegrationEventTypes.TrialLifecycleEmailV1, $"trial-email-audit|{auditEvent.EventId:N}",
            It.IsAny<ReadOnlyMemory<byte>>(), auditEvent.TenantId, auditEvent.WorkspaceId, auditEvent.ProjectId,
            CancellationToken.None), Times.Once);
        ReadOnlyMemory<byte> payload = Assert.IsType<ReadOnlyMemory<byte>>(Assert.Single(outbox.Invocations).Arguments[3]);
        TrialLifecycleEmailIntegrationEnvelope? envelope =
            JsonSerializer.Deserialize<TrialLifecycleEmailIntegrationEnvelope>(payload.Span, IntegrationEventJson.Options);
        Assert.NotNull(envelope);
        Assert.Equal(TrialLifecycleEmailTrigger.Converted, envelope.Trigger);
        Assert.Equal(expectedTier, envelope.TargetTier);
    }
}
