using ArchLucid.Application.Notifications.Email;
using ArchLucid.Application.Notifications.Email.Models;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Notifications;
using ArchLucid.Core.Notifications.Email;
using ArchLucid.Persistence.Notifications;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Notifications.Email;

[Trait("Category", "Unit")]
public sealed class RecurrenceCompletionEmailDispatcherTests
{
    [Fact]
    public async Task TryDispatchAsync_records_ledger_after_render()
    {
        List<string> order = [];
        Mock<ISentEmailLedger> ledger = new();
        ledger.Setup(l => l.IsRecordedAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        ledger.Setup(l => l.TryRecordSentAsync(It.IsAny<SentEmailLedgerEntry>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("ledger"))
            .ReturnsAsync(true);

        Mock<IEmailProvider> provider = new();
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("send"))
            .Returns(Task.CompletedTask);

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("render"))
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger.Object,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Guid tenantId = Guid.Parse("17171717-1717-1717-1717-171717171717");
        Guid scheduleId = Guid.Parse("18181818-1818-1818-1818-181818181818");
        Guid triggeredRunId = Guid.Parse("19191919-1919-1919-1919-191919191919");
        Guid sourceRunId = Guid.Parse("1a1a1a1a-1a1a-1a1a-1a1a-1a1a1a1a1a1a");

        bool sent = await sut.TryDispatchAsync(
            tenantId,
            scheduleId,
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 2,
            resolvedFindingCount: 1,
            sourceRunId,
            ["ops@example.test"],
            null,
            CancellationToken.None);

        sent.Should().BeTrue();
        order.Should().Equal("render", "send", "ledger");
    }

    [Fact]
    public async Task TryDispatchAsync_render_failure_does_not_block_retry()
    {
        InMemorySentEmailLedger ledger = new();
        int renderAttempts = 0;
        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                renderAttempts++;

                if (renderAttempts == 1)
                    return Task.FromException<string>(new InvalidOperationException("render failed"));

                return Task.FromResult("<p>ok</p>");
            });
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ok");

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Guid tenantId = Guid.Parse("21212121-2121-2121-2121-212121212121");
        Guid scheduleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Guid triggeredRunId = Guid.Parse("23232323-2323-2323-2323-232323232323");
        Guid sourceRunId = Guid.Parse("24242424-2424-2424-2424-242424242424");

        Func<Task> firstAttempt = () => sut.TryDispatchAsync(
            tenantId,
            scheduleId,
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            sourceRunId,
            ["ops@example.test"],
            null,
            CancellationToken.None);

        await firstAttempt.Should().ThrowAsync<InvalidOperationException>();

        bool secondAttempt = await sut.TryDispatchAsync(
            tenantId,
            scheduleId,
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            sourceRunId,
            ["ops@example.test"],
            null,
            CancellationToken.None);

        secondAttempt.Should().BeTrue("template render failures must not reserve the recurrence completion ledger");
        provider.Verify(
            p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryDispatchAsync_returns_true_when_all_mailboxes_already_recorded()
    {
        Guid tenantId = Guid.Parse("29292929-2929-2929-2929-292929292929");
        Guid scheduleId = Guid.Parse("2a2a2a2a-2a2a-2a2a-2a2a-2a2a2a2a2a2a");
        Guid triggeredRunId = Guid.Parse("2b2b2b2b-2b2b-2b2b-2b2b-2b2b2b2b2b2b");
        Guid sourceRunId = Guid.Parse("2c2c2c2c-2c2c-2c2c-2c2c-2c2c2c2c2c2c");
        const string mailbox = "ops@example.test";
        string runHex = triggeredRunId.ToString("N");
        string idempotencyKey =
            $"recurrence-completion:{tenantId:N}:{scheduleId:N}:{runHex}:{mailbox.ToLowerInvariant()}";

        InMemorySentEmailLedger ledger = new();
        await ledger.TryRecordSentAsync(
            new SentEmailLedgerEntry(
                idempotencyKey,
                tenantId,
                RecurrenceCompletionEmailDispatcher.TemplateId,
                "test-provider",
                null),
            CancellationToken.None);

        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");

        Mock<IEmailTemplateRenderer> renderer = new(MockBehavior.Strict);

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        bool sent = await sut.TryDispatchAsync(
            tenantId,
            scheduleId,
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            sourceRunId,
            [mailbox],
            null,
            CancellationToken.None);

        sent.Should().BeTrue("a completed send must replay successfully even without a renderer");
        provider.Verify(
            p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
        renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryDispatchAsync_renders_once_for_only_the_unrecorded_mailboxes()
    {
        Guid tenantId = Guid.NewGuid();
        Guid scheduleId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        const string providerName = "test-provider";
        InMemorySentEmailLedger ledger = new();
        string replayKey = $"recurrence-completion:{tenantId:N}:{scheduleId:N}:{runId:N}:already@example.test";
        await ledger.TryRecordSentAsync(new SentEmailLedgerEntry(
            replayKey, tenantId, RecurrenceCompletionEmailDispatcher.TemplateId, providerName, null), CancellationToken.None);

        List<string> sentMailboxes = [];
        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns(providerName);
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((message, _) => sentMailboxes.Add(message.To))
            .Returns(Task.CompletedTask);

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("<p>Ready</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Ready");
        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions());
        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object, provider.Object, ledger, options.Object, NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        bool sent = await sut.TryDispatchAsync(tenantId, scheduleId, runId, "Weekly scan", 1, 0, Guid.NewGuid(),
            ["already@example.test", "one@example.test", "two@example.test"], null, CancellationToken.None);

        sent.Should().BeTrue();
        sentMailboxes.Should().Equal("one@example.test", "two@example.test");
        renderer.Verify(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Once);
        renderer.Verify(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TryDispatchAsync_throws_when_to_mailboxes_is_null()
    {
        RecurrenceCompletionEmailDispatcher sut = new(
            Mock.Of<IEmailTemplateRenderer>(),
            Mock.Of<IEmailProvider>(),
            Mock.Of<ISentEmailLedger>(),
            Mock.Of<IOptionsMonitor<EmailNotificationOptions>>(),
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Func<Task> act = () => sut.TryDispatchAsync(
            Guid.Parse("31313131-3131-3131-3131-313131313131"),
            Guid.Parse("32323232-3232-3232-3232-323232323232"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("34343434-3434-3434-3434-343434343434"),
            toMailboxes: null!,
            architectureId: null,
            CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("toMailboxes");
    }

    [Fact]
    public async Task TryDispatchAsync_returns_false_when_all_mailboxes_blank()
    {
        InMemorySentEmailLedger ledger = new();
        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        bool sent = await sut.TryDispatchAsync(
            Guid.Parse("25252525-2525-2525-2525-252525252525"),
            Guid.Parse("26262626-2626-2626-2626-262626262626"),
            Guid.Parse("27272727-2727-2727-2727-272727272727"),
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("28282828-2828-2828-2828-282828282828"),
            [" ", ""],
            null,
            CancellationToken.None);

        sent.Should().BeFalse();
        provider.Verify(
            p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryDispatchAsync_uses_nested_architecture_url_when_architecture_id_is_known()
    {
        RecurrenceCompletionEmailModel? captured = null;
        InMemorySentEmailLedger ledger = new();
        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, CancellationToken>((_, model, _) =>
            {
                captured = model as RecurrenceCompletionEmailModel;
            })
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions
        {
            ProductDisplayName = "ArchLucid",
            OperatorBaseUrl = "https://app.example.com",
        });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Guid architectureId = Guid.Parse("29292929-2929-2929-2929-292929292929");
        Guid triggeredRunId = Guid.Parse("2a2a2a2a-2a2a-2a2a-2a2a-2a2a2a2a2a2a");
        string runHex = triggeredRunId.ToString("N");

        bool sent = await sut.TryDispatchAsync(
            Guid.Parse("2b2b2b2b-2b2b-2b2b-2b2b-2b2b2b2b2b2b"),
            Guid.Parse("2c2c2c2c-2c2c-2c2c-2c2c-2c2c2c2c2c2c"),
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("2d2d2d2d-2d2d-2d2d-2d2d-2d2d2d2d2d2d"),
            ["ops@example.test"],
            architectureId,
            CancellationToken.None);

        sent.Should().BeTrue();
        captured.Should().NotBeNull();
        captured!.RunDetailUrl.Should().Be(
            $"https://app.example.com/architecture/architectures/{architectureId:D}/reviews/{runHex}");
        captured.RunDetailUrl.Should().NotContain("/architecture/reviews/" + runHex);
    }

    [Fact]
    public async Task TryDispatchAsync_uses_peer_review_url_when_architecture_id_is_missing()
    {
        RecurrenceCompletionEmailModel? captured = null;
        InMemorySentEmailLedger ledger = new();
        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, CancellationToken>((_, model, _) =>
            {
                captured = model as RecurrenceCompletionEmailModel;
            })
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions
        {
            ProductDisplayName = "ArchLucid",
            OperatorBaseUrl = "https://app.example.com",
        });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            ledger,
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Guid triggeredRunId = Guid.Parse("2e2e2e2e-2e2e-2e2e-2e2e-2e2e2e2e2e2e");
        string runHex = triggeredRunId.ToString("N");

        bool sent = await sut.TryDispatchAsync(
            Guid.Parse("2f2f2f2f-2f2f-2f2f-2f2f-2f2f2f2f2f2f"),
            Guid.Parse("30303030-3030-3030-3030-303030303030"),
            triggeredRunId,
            scheduleName: "Weekly scan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("31313131-3131-3131-3131-313131313131"),
            ["ops@example.test"],
            null,
            CancellationToken.None);

        sent.Should().BeTrue();
        captured.Should().NotBeNull();
        captured!.RunDetailUrl.Should().Be($"https://app.example.com/architecture/reviews/{runHex}");
    }

    [Fact]
    public async Task TryDispatchAsync_throws_for_whitespace_only_schedule_name()
    {
        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            Mock.Of<IEmailTemplateRenderer>(),
            Mock.Of<IEmailProvider>(),
            new InMemorySentEmailLedger(),
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        Func<Task> act = () => sut.TryDispatchAsync(
            Guid.Parse("2f2f2f2f-2f2f-2f2f-2f2f-2f2f2f2f2f2f"),
            Guid.Parse("30303030-3030-3030-3030-303030303030"),
            Guid.Parse("2e2e2e2e-2e2e-2e2e-2e2e-2e2e2e2e2e2e"),
            scheduleName: "   ",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("31313131-3131-3131-3131-313131313131"),
            ["ops@example.test"],
            null,
            CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithParameterName("scheduleName");
    }

    [Fact]
    public async Task TryDispatchAsync_strips_embedded_crlf_from_schedule_name_in_template_model()
    {
        RecurrenceCompletionEmailModel? capturedModel = null;

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, CancellationToken>((_, model, _) => capturedModel = model as RecurrenceCompletionEmailModel)
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            new InMemorySentEmailLedger(),
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        bool sent = await sut.TryDispatchAsync(
            Guid.Parse("32323232-3232-3232-3232-323232323232"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("34343434-3434-3434-3434-343434343434"),
            scheduleName: "Weekly scan\r\nBcc: injected@evil.test",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("35353535-3535-3535-3535-353535353535"),
            ["ops@example.test"],
            null,
            CancellationToken.None);

        sent.Should().BeTrue();
        capturedModel.Should().NotBeNull();
        capturedModel!.ScheduleName.Should().Be("Weekly scan Bcc: injected@evil.test");
        capturedModel.ScheduleName.Should().NotContain("\r");
        capturedModel.ScheduleName.Should().NotContain("\n");
    }

    [Fact]
    public async Task TryDispatchAsync_strips_embedded_vertical_tab_from_schedule_name_in_template_model()
    {
        RecurrenceCompletionEmailModel? capturedModel = null;

        Mock<IEmailTemplateRenderer> renderer = new();
        renderer.Setup(r => r.RenderHtmlAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, CancellationToken>((_, model, _) => capturedModel = model as RecurrenceCompletionEmailModel)
            .ReturnsAsync("<p>x</p>");
        renderer.Setup(r => r.RenderTextAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("x");

        Mock<IEmailProvider> provider = new();
        provider.SetupGet(p => p.ProviderName).Returns("test-provider");
        provider.Setup(p => p.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IOptionsMonitor<EmailNotificationOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new EmailNotificationOptions { ProductDisplayName = "ArchLucid" });

        RecurrenceCompletionEmailDispatcher sut = new(
            renderer.Object,
            provider.Object,
            new InMemorySentEmailLedger(),
            options.Object,
            NullLogger<RecurrenceCompletionEmailDispatcher>.Instance);

        bool sent = await sut.TryDispatchAsync(
            Guid.Parse("36363636-3636-3636-3636-363636363636"),
            Guid.Parse("37373737-3737-3737-3737-373737373737"),
            Guid.Parse("38383838-3838-3838-3838-383838383838"),
            scheduleName: "Weekly\u000Bscan",
            newFindingCount: 1,
            resolvedFindingCount: 0,
            Guid.Parse("39393939-3939-3939-3939-393939393939"),
            ["ops@example.test"],
            null,
            CancellationToken.None);

        sent.Should().BeTrue();
        capturedModel.Should().NotBeNull();
        capturedModel!.ScheduleName.Should().Be("Weekly scan");
        capturedModel.ScheduleName.Should().NotContain("\u000B");
    }
}
