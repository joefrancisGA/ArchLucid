using ArchLucid.Application.ExecDigest;
using ArchLucid.Application.Notifications.Email;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Notifications;
using ArchLucid.Core.Notifications.Email;
using ArchLucid.Persistence.Notifications;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Notifications.Email;

[Trait("Category", "Unit")]
public sealed class WeeklyTemplatedEmailReplayTests
{
    private const string WeekKey = "2026-W48";
    private const string Recorded = "recorded@example.com";
    private const string PendingOne = "pending-one@example.com";
    private const string PendingTwo = "pending-two@example.com";

    [Theory]
    [InlineData("report")]
    [InlineData("summary")]
    [InlineData("digest")]
    public async Task Completed_replay_succeeds_without_rendering_or_sending(string variant)
    {
        DispatchFixture fixture = new(variant);
        await fixture.RecordAsync(Recorded);
        fixture.Renderer
            .Setup(r => r.RenderHtmlAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Renderer unavailable"));

        Assert.True(await fixture.DispatchAsync([" RECORDED@example.com ", Recorded]));

        fixture.Renderer.VerifyNoOtherCalls();
        fixture.Provider.Verify(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("report")]
    [InlineData("summary")]
    [InlineData("digest")]
    public async Task Partial_replay_renders_once_and_sends_only_pending_mailboxes(string variant)
    {
        DispatchFixture fixture = new(variant);
        await fixture.RecordAsync(Recorded);
        fixture.Renderer.Setup(r => r.RenderHtmlAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None))
            .ReturnsAsync("<p>weekly report</p>");
        fixture.Renderer.Setup(r => r.RenderTextAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None))
            .ReturnsAsync("weekly report");
        List<EmailMessage> sent = [];
        fixture.Provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent.Add(message))
            .Returns(Task.CompletedTask);

        Assert.True(await fixture.DispatchAsync([Recorded, PendingOne, PendingTwo, PendingOne.ToUpperInvariant()]));

        Assert.Equal(new[] { PendingOne, PendingTwo }, sent.Select(message => message.To));
        foreach (EmailMessage message in sent)
        {
            Assert.Equal("<p>weekly report</p>", message.HtmlBody);
            Assert.Equal("weekly report", message.TextBody);
            Assert.Equal(fixture.KeyFor(message.To), message.IdempotencyKey);
            Assert.Equal(fixture.EventType, message.Tags?.EventType);
            Assert.Equal(fixture.TenantId, message.Tags?.TenantId);
            Assert.True(await fixture.Ledger.IsRecordedAsync(fixture.TenantId, fixture.KeyFor(message.To), CancellationToken.None));
        }

        fixture.Renderer.Verify(r => r.RenderHtmlAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None), Times.Once);
        fixture.Renderer.Verify(r => r.RenderTextAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData("report")]
    [InlineData("summary")]
    [InlineData("digest")]
    public async Task Pending_render_failure_does_not_send_or_mark_mailbox(string variant)
    {
        DispatchFixture fixture = new(variant);
        InvalidOperationException unavailable = new("Renderer unavailable");
        fixture.Renderer.Setup(r => r.RenderHtmlAsync(fixture.TemplateId, It.IsAny<object>(), CancellationToken.None))
            .ThrowsAsync(unavailable);

        Assert.Same(unavailable, await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.DispatchAsync([PendingOne])));

        fixture.Provider.Verify(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(await fixture.Ledger.IsRecordedAsync(fixture.TenantId, fixture.KeyFor(PendingOne), CancellationToken.None));
    }

    private sealed class DispatchFixture
    {
        private const string DashboardUrl = "https://operator.example.com/architecture/reviews";
        private readonly Func<IReadOnlyList<string>, Task<bool>> _dispatch;
        private readonly string _keyPrefix;

        internal DispatchFixture(string variant)
        {
            Provider.SetupGet(p => p.ProviderName).Returns("test");
            Mock<IOptionsMonitor<EmailNotificationOptions>> options = new(MockBehavior.Strict);
            options.SetupGet(o => o.CurrentValue).Returns(new EmailNotificationOptions
            {
                OperatorBaseUrl = "https://operator.example.com",
            });

            switch (variant)
            {
                case "report":
                    TemplateId = WeeklySponsorReportEmailDispatcher.TemplateId;
                    _keyPrefix = EventType = "weekly-sponsor-report";
                    WeeklySponsorReportEmailDispatcher report = new(Renderer.Object, Provider.Object, Ledger, options.Object,
                        NullLogger<WeeklySponsorReportEmailDispatcher>.Instance);
                    _dispatch = mailboxes => report.TryDispatchAsync(TenantId, WeekKey, "0123456789abcdef",
                        "Review summary", DashboardUrl, "Week 48", mailboxes, CancellationToken.None);
                    break;
                case "summary":
                    TemplateId = WeeklySponsorSummaryEmailDispatcher.TemplateId;
                    _keyPrefix = EventType = "weekly-sponsor-summary";
                    WeeklySponsorSummaryEmailDispatcher summary = new(Renderer.Object, Provider.Object, Ledger, options.Object,
                        NullLogger<WeeklySponsorSummaryEmailDispatcher>.Instance);
                    _dispatch = mailboxes => summary.TryDispatchAsync(TenantId, WeekKey, "0123456789abcdef",
                        "Review summary", DashboardUrl, "Week 48", mailboxes, CancellationToken.None);
                    break;
                case "digest":
                    TemplateId = ExecDigestEmailDispatcher.TemplateId;
                    _keyPrefix = "exec-digest";
                    EventType = "exec-digest-weekly";
                    ExecDigestEmailDispatcher digest = new(Renderer.Object, Provider.Object, Ledger, options.Object,
                        NullLogger<ExecDigestEmailDispatcher>.Instance);
                    ExecDigestComposition composition = new("Week 48", null, 0, [], null, DashboardUrl, DashboardUrl, null);
                    _dispatch = mailboxes => digest.TryDispatchAsync(TenantId, WeekKey, composition, mailboxes,
                        "https://operator.example.com/unsubscribe", CancellationToken.None);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(variant));
            }
        }

        internal Guid TenantId { get; } = Guid.NewGuid();
        internal string TemplateId { get; }
        internal string EventType { get; }
        internal Mock<IEmailTemplateRenderer> Renderer { get; } = new(MockBehavior.Strict);
        internal Mock<IEmailProvider> Provider { get; } = new(MockBehavior.Strict);
        internal InMemorySentEmailLedger Ledger { get; } = new();

        internal string KeyFor(string mailbox) => $"{_keyPrefix}:{TenantId:N}:{WeekKey}:{mailbox}";

        internal Task<bool> RecordAsync(string mailbox) =>
            Ledger.TryRecordSentAsync(new SentEmailLedgerEntry(KeyFor(mailbox), TenantId, TemplateId, "test", null),
                CancellationToken.None);

        internal Task<bool> DispatchAsync(IReadOnlyList<string> mailboxes) => _dispatch(mailboxes);
    }
}
