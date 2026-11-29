using System.Net;

using ArchLucid.Application.Governance;

using FluentAssertions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Polly;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernanceSlaEscalationWebhookRetryPipelineTests
{
    private sealed class StatusSequenceHandler(HttpStatusCode status, int successAfterAttemptInclusive)
        : HttpMessageHandler
    {
        private int _attemptOrdinal;

        public int SendInvocationCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _attemptOrdinal++;

            SendInvocationCount++;

            return Task.FromResult(_attemptOrdinal == successAfterAttemptInclusive
                ? new HttpResponseMessage(HttpStatusCode.OK)
                : new HttpResponseMessage(status));
        }
    }

    [Fact]
    public async Task ExecuteAsync_OnPersistent503_InvokesHandlerFourTimes_before_returning_terminal_503()
    {
        StatusSequenceHandler capturing = new(HttpStatusCode.ServiceUnavailable, successAfterAttemptInclusive: 999);
        using HttpMessageInvoker invoker = new(capturing, disposeHandler: true);

        ResiliencePipeline<HttpResponseMessage> pipeline =
            GovernanceSlaEscalationWebhookRetryPipeline.Create(
                NullLogger.Instance,
                "test-approval",
                static _ => TimeSpan.Zero);

        using HttpResponseMessage response = await pipeline.ExecuteAsync(
            async ct =>
            {
                using HttpRequestMessage req = new(HttpMethod.Post, "https://example.test/governance/sla");
                return await invoker.SendAsync(req, ct);
            },
            CancellationToken.None);

        capturing.SendInvocationCount.Should().Be(4);
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task ExecuteAsync_OnSecondAttemptSuccess_short_circuits_retries()
    {
        StatusSequenceHandler capturing =
            new(HttpStatusCode.InternalServerError, successAfterAttemptInclusive: 2);
        using HttpMessageInvoker invoker = new(capturing, disposeHandler: true);

        ResiliencePipeline<HttpResponseMessage> pipeline =
            GovernanceSlaEscalationWebhookRetryPipeline.Create(NullLogger.Instance, "tid", static _ => TimeSpan.Zero);

        using HttpResponseMessage response = await pipeline.ExecuteAsync(
            async ct =>
            {
                using HttpRequestMessage req = new(HttpMethod.Post, "https://example.test/webhook");

                return await invoker.SendAsync(req, ct);
            },
            CancellationToken.None);

        capturing.SendInvocationCount.Should().Be(2);

        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_On400_does_not_retry()
    {
        StatusSequenceHandler capturing = new(HttpStatusCode.BadRequest, successAfterAttemptInclusive: 999);
        using HttpMessageInvoker invoker = new(capturing, disposeHandler: true);

        ResiliencePipeline<HttpResponseMessage> pipeline =
            GovernanceSlaEscalationWebhookRetryPipeline.Create(NullLogger.Instance, "bad", static _ => TimeSpan.Zero);

        using HttpResponseMessage response = await pipeline.ExecuteAsync(
            async ct =>
            {
                using HttpRequestMessage req = new(HttpMethod.Post, "https://example.test/x");

                return await invoker.SendAsync(req, ct);
            },
            CancellationToken.None);

        capturing.SendInvocationCount.Should().Be(1);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_disposes_discarded_response_once_and_leaves_terminal_response_to_caller(bool logWarnings)
    {
        TrackingResponse retryResponse = new(HttpStatusCode.ServiceUnavailable);
        using TrackingResponse terminalResponse = new(HttpStatusCode.OK);
        ILogger logger = logWarnings ? new WarningLogger() : NullLogger.Instance;
        ResiliencePipeline<HttpResponseMessage> pipeline =
            GovernanceSlaEscalationWebhookRetryPipeline.Create(logger, "test-approval", static _ => TimeSpan.Zero);
        int attempts = 0;

        HttpResponseMessage result = await pipeline.ExecuteAsync(
            _ => new ValueTask<HttpResponseMessage>(++attempts == 1 ? retryResponse : terminalResponse),
            CancellationToken.None);

        Assert.Equal(2, attempts);
        Assert.Same(terminalResponse, result);
        Assert.Equal(1, retryResponse.DisposeCount);
        Assert.Equal(0, terminalResponse.DisposeCount);
    }

    private sealed class TrackingResponse(HttpStatusCode status) : HttpResponseMessage(status)
    {
        public int DisposeCount { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                DisposeCount++;

            base.Dispose(disposing);
        }
    }

    private sealed class WarningLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) { }
    }
}
