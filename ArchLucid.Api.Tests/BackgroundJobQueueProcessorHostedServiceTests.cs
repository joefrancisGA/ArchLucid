using ArchLucid.Application.Jobs;
using ArchLucid.Application.Operations;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Jobs;
using ArchLucid.TestSupport;

using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BackgroundJobQueueProcessorHostedServiceTests
{
    [Fact]
    public async Task ExecuteAsync_handles_shutdown_cancellation_token_gracefully()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();

        var options = new BackgroundJobsOptions { ProcessorReceiveBatchSize = 1, ProcessorIdlePollMilliseconds = 10 };

        var sut = new BackgroundJobQueueProcessorHostedService(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(options));

        using var cts = new CancellationTokenSource();

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .Returns<int, TimeSpan?, CancellationToken>((m, v, ct) =>
            {
                cts.Cancel(); // Simulate shutdown during the first pull
                throw new OperationCanceledException(ct);
            });

        Func<Task> act = async () => await sut.StartAsync(cts.Token);

        // Ensure it doesn't throw unhandled exception on graceful shutdown
        await act.Should().NotThrowAsync();

        // the background task should have finished
        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_skips_when_ShouldDeleteQueueMessageImmediately_is_true()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();

        var options = new BackgroundJobsOptions { ProcessorReceiveBatchSize = 1 };

        var sut = new BackgroundJobQueueProcessorHostedService(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(options));

        using var cts = new CancellationTokenSource();
        int pulls = 0;

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        var queueMessage = QueuesModelFactory.QueueMessage("msg-id", "receipt", "job-1", 1);

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                    return Azure.Response.FromValue(new[] { queueMessage }, new Mock<Azure.Response>().Object);
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(false, true, true, null));

        queueClient.Setup(q => q.DeleteMessageAsync("msg-id", "receipt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);

        // Wait briefly for background execution
        await Task.Delay(100);

        queueClient.Verify(q => q.DeleteMessageAsync("msg-id", "receipt", It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_leaves_message_when_prepare_returns_not_claimable()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();

        var options = new BackgroundJobsOptions { ProcessorReceiveBatchSize = 1 };

        var sut = new BackgroundJobQueueProcessorHostedService(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(options));

        using var cts = new CancellationTokenSource();
        int pulls = 0;

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        var queueMessage = QueuesModelFactory.QueueMessage("msg-id", "receipt", "job-claim-race", 1);

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                    return Azure.Response.FromValue(new[] { queueMessage }, new Mock<Azure.Response>().Object);

                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-claim-race", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(false, false, false, null));

        await sut.StartAsync(CancellationToken.None);

        await Task.Delay(100);

        queueClient.Verify(
            q => q.DeleteMessageAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_uses_background_jobs_options_receive_batch_size_when_pulling_messages()
    {
        const int expectedBatchSize = 9;
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = expectedBatchSize,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        int capturedMaxMessages = 0;

        using CancellationTokenSource cts = new();

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .Returns<int, TimeSpan?, CancellationToken>((maxMessages, _, ct) =>
            {
                capturedMaxMessages = maxMessages;
                cts.Cancel();

                throw new OperationCanceledException(ct);
            });

        await sut.StartAsync(cts.Token);

        for (int i = 0; i < 100 && capturedMaxMessages == 0; i++)
            await Task.Delay(20);

        capturedMaxMessages.Should().Be(expectedBatchSize);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_exits_cleanly_when_stopped_during_idle_poll_between_pulls()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 25,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Azure.Response.FromValue(Array.Empty<QueueMessage>(), Mock.Of<Azure.Response>()));

        await sut.StartAsync(CancellationToken.None);

        await Task.Delay(80);

        Func<Task> stopHost = async () => await sut.StopAsync(CancellationToken.None);
        await stopHost.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ProcessOneMessageAsync_marks_terminal_failure_when_work_unit_json_invalid()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("bad-json", "rcpt-bad", "job-bad", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow row = new()
        {
            JobId = "job-bad",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-bad", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, row));

        repo.Setup(r => r.GetAsync("job-bad", It.IsAny<CancellationToken>()))
            .ReturnsAsync(row);

        queueClient.Setup(q => q.DeleteMessageAsync("bad-json", "rcpt-bad", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync("job-bad", "Invalid job payload.", 1, It.IsAny<CancellationToken>()),
            Times.Once);
        queueClient.Verify(q => q.DeleteMessageAsync("bad-json", "rcpt-bad", It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_cancel_requested_before_invalid_payload()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        OperationCancellationRegistry cancellationRegistry = new();
        string jobId = "job-bad-cancel";
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        cancellationRegistry.TryRequestCancel(scope, OperationIdCodec.ForJob(jobId));

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            cancellationRegistry,
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("bad-cancel", "rcpt-bad-cancel", jobId, 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow row = new()
        {
            JobId = jobId,
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, row));

        repo.Setup(r => r.MarkCanceledAsync(jobId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        queueClient.Setup(q => q.DeleteMessageAsync("bad-cancel", "rcpt-bad-cancel", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        repo.Verify(
            r => r.MarkCanceledAsync(jobId, It.IsAny<CancellationToken>()),
            Times.Once);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_invalid_payload_job_already_canceled()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("bad-canceled", "rcpt-bad-canceled", "job-bad-canceled", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow runningRow = new()
        {
            JobId = "job-bad-canceled",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        BackgroundJobRow canceledRow = new()
        {
            JobId = "job-bad-canceled",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Canceled",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-bad-canceled", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, runningRow));

        repo.Setup(r => r.GetAsync("job-bad-canceled", It.IsAny<CancellationToken>()))
            .ReturnsAsync(canceledRow);

        queueClient.Setup(q => q.DeleteMessageAsync("bad-canceled", "rcpt-bad-canceled", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_cancel_visible_before_invalid_payload_assignment()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        int getAsyncCalls = 0;

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "bad-cancel-reread",
            "rcpt-bad-cancel-reread",
            "job-bad-cancel-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow runningRow = new()
        {
            JobId = "job-bad-cancel-reread",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        BackgroundJobRow canceledRow = new()
        {
            JobId = "job-bad-cancel-reread",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Canceled",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-bad-cancel-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, runningRow));

        repo.Setup(r => r.GetAsync("job-bad-cancel-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls == 1 ? runningRow : canceledRow;
            });

        queueClient.Setup(q => q.DeleteMessageAsync("bad-cancel-reread", "rcpt-bad-cancel-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(1, "invalid payload handling should re-read cancel state before MarkFailedTerminal");

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_cancel_visible_after_invalid_payload_log()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        int getAsyncCalls = 0;

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "bad-cancel-post-log",
            "rcpt-bad-cancel-post-log",
            "job-bad-cancel-post-log",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow runningRow = new()
        {
            JobId = "job-bad-cancel-post-log",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        BackgroundJobRow canceledRow = new()
        {
            JobId = "job-bad-cancel-post-log",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Canceled",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-bad-cancel-post-log", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, runningRow));

        repo.Setup(r => r.GetAsync("job-bad-cancel-post-log", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls <= 2 ? runningRow : canceledRow;
            });

        queueClient.Setup(q => q.DeleteMessageAsync("bad-cancel-post-log", "rcpt-bad-cancel-post-log", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(2, "invalid payload handling should re-read cancel state after logging");

        await sut.StopAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    public async Task ProcessOneMessageAsync_schedules_retry_when_executor_fails_within_max_retries(int capacity)
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("export failed"));

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = capacity,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-retry", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));

        BackgroundJobRow row = new()
        {
            JobId = "job-retry",
            WorkUnitJson = workJson,
            RetryCount = 0,
            MaxRetries = 2,
            State = "Running",
        };

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("msg-retry", "rcpt-retry", "job-retry", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-retry", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, row));
        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        BackgroundJobRow current = row;
        repo.Setup(r => r.GetAsync("job-retry", It.IsAny<CancellationToken>())).ReturnsAsync(() => current);
        repo.Setup(r => r.MarkPendingRetryAsync("job-retry", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => current = new BackgroundJobRow
            {
                JobId = row.JobId,
                State = "Pending",
                RetryCount = 1,
            })
            .ReturnsAsync(true);

        queueClient.Setup(q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response<SendReceipt>>());

        TaskCompletionSource<bool> acknowledged = new(TaskCreationOptions.RunContinuationsAsynchronously);
        queueClient.Setup(q => q.DeleteMessageAsync("msg-retry", "rcpt-retry", It.IsAny<CancellationToken>()))
            .Callback(() => acknowledged.TrySetResult(true))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        try
        {
            await acknowledged.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            await sut.StopAsync(CancellationToken.None);
        }

        repo.Verify(
            r => r.MarkPendingRetryAsync("job-retry", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
        queueClient.Verify(q => q.SendMessageAsync("job-retry", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_succeeded_when_job_canceled_during_execution()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        string jobState = "Running";

        BackgroundJobRow BuildRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 0,
                State = jobState,
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                jobState = "Canceled";
                await release.Task.WaitAsync(ct);

                return new BackgroundJobFile("report.docx", "application/octet-stream", []);
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("msg-cancel", "rcpt-cancel", "job-cancel", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRow()));

        repo.Setup(r => r.GetAsync("job-cancel", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => BuildRow());

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel", "rcpt-cancel", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkSucceededAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(q => q.DeleteMessageAsync("msg-cancel", "rcpt-cancel", It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_pending_retry_when_job_canceled_during_failed_execution()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-fail", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        string jobState = "Running";

        BackgroundJobRow BuildRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-fail",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = jobState,
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                jobState = "Canceled";
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed after cancel");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("msg-cancel-fail", "rcpt-cancel-fail", "job-cancel-fail", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-fail", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRow()));

        repo.Setup(r => r.GetAsync("job-cancel-fail", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => BuildRow());

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-fail", "rcpt-cancel-fail", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkPendingRetryAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-fail", "rcpt-cancel-fail", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_job_canceled_during_failed_execution()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-terminal", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        string jobState = "Running";

        BackgroundJobRow BuildRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-terminal",
                WorkUnitJson = workJson,
                RetryCount = 2,
                MaxRetries = 2,
                State = jobState,
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                jobState = "Canceled";
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed after cancel");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage("msg-cancel-terminal", "rcpt-cancel-terminal", "job-cancel-terminal", 1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRow()));

        repo.Setup(r => r.GetAsync("job-cancel-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => BuildRow());

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-terminal", "rcpt-cancel-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-terminal", "rcpt-cancel-terminal", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_cancel_visible_on_second_state_read()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-terminal-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-terminal-reread",
                WorkUnitJson = workJson,
                RetryCount = 2,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-terminal-reread",
                WorkUnitJson = workJson,
                RetryCount = 2,
                MaxRetries = 2,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed on terminal attempt");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-terminal-reread",
            "rcpt-cancel-terminal-reread",
            "job-cancel-terminal-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-terminal-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-terminal-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls == 1 ? BuildRunningRow() : BuildCanceledRow();
            });

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-terminal-reread", "rcpt-cancel-terminal-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(1, "terminal failure handling should re-read cancel state before marking Failed");

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-terminal-reread", "rcpt-cancel-terminal-reread", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_pending_retry_when_cancel_visible_before_retry_assignment()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-retry-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-retry-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-retry-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before retry assignment");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-retry-reread",
            "rcpt-cancel-retry-reread",
            "job-cancel-retry-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-retry-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-retry-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls == 1 ? BuildRunningRow() : BuildCanceledRow();
            });

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-retry-reread", "rcpt-cancel-retry-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkPendingRetryAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(1, "retry scheduling should re-read cancel state before MarkPendingRetry");

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-retry-reread", "rcpt-cancel-retry-reread", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_pending_retry_when_cancel_visible_before_pending_retry_assignment()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-pending-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-pending-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-pending-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before pending retry assignment");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-pending-reread",
            "rcpt-cancel-pending-reread",
            "job-cancel-pending-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-pending-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-pending-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls < 3 ? BuildRunningRow() : BuildCanceledRow();
            });

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-pending-reread", "rcpt-cancel-pending-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkPendingRetryAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(2, "retry scheduling should re-read cancel state before MarkPendingRetry assignment");

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_send_retry_notification_when_cancel_visible_before_queue_send()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-retry-send", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        string jobState = "Running";

        BackgroundJobRow BuildRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-retry-send",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = jobState,
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before retry notification");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = 100,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-retry-send",
            "rcpt-cancel-retry-send",
            "job-cancel-retry-send",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-retry-send", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRow()));

        repo.Setup(r => r.GetAsync("job-cancel-retry-send", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                BackgroundJobRow observed = BuildRow();
                if (jobState == "Pending")
                    jobState = "Canceled";

                return observed;
            });

        repo.Setup(r => r.MarkPendingRetryAsync("job-cancel-retry-send", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => jobState = "Pending")
            .ReturnsAsync(true);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-retry-send", "rcpt-cancel-retry-send", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(3500, CancellationToken.None);

        queueClient.Verify(
            q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-retry-send", "rcpt-cancel-retry-send", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_send_retry_notification_when_cancel_visible_before_send_after_pre_send_read()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-retry-send-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        bool retryMarkedPending = false;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-retry-send-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-retry-send-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before retry send assignment");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = 100,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-retry-send-reread",
            "rcpt-cancel-retry-send-reread",
            "job-cancel-retry-send-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.MarkPendingRetryAsync("job-cancel-retry-send-reread", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => retryMarkedPending = true)
            .ReturnsAsync(true);

        repo.Setup(r => r.GetAsync("job-cancel-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => retryMarkedPending ? BuildCanceledRow() : BuildRunningRow());

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-retry-send-reread", "rcpt-cancel-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(3500, CancellationToken.None);

        queueClient.Verify(
            q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_send_retry_notification_when_failed_visible_before_send_after_backoff()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-failed-retry-send-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        bool retryMarkedPending = false;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-failed-retry-send-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildFailedRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-failed-retry-send-reread",
                WorkUnitJson = workJson,
                RetryCount = 2,
                MaxRetries = 2,
                State = "Failed",
                Error = "handled elsewhere",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before retry send assignment");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = 100,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-failed-retry-send-reread",
            "rcpt-failed-retry-send-reread",
            "job-failed-retry-send-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-failed-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.MarkPendingRetryAsync("job-failed-retry-send-reread", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => retryMarkedPending = true)
            .ReturnsAsync(true);

        repo.Setup(r => r.GetAsync("job-failed-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => retryMarkedPending ? BuildFailedRow() : BuildRunningRow());

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-failed-retry-send-reread", "rcpt-failed-retry-send-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(3500, CancellationToken.None);

        queueClient.Verify(
            q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_succeeded_when_cancel_visible_before_success_assignment()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        Mock<IBackgroundJobResultBlobAccessor> blobs = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-success-reread", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-success-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 0,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-success-reread",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 0,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                return new BackgroundJobFile("report.docx", "application/octet-stream", []);
            });

        blobs
            .Setup(b => b.UploadAsync("job-cancel-success-reread", It.IsAny<BackgroundJobFile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("blob-name");

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(blobs.Object);
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-success-reread",
            "rcpt-cancel-success-reread",
            "job-cancel-success-reread",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-success-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-success-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls == 1 ? BuildRunningRow() : BuildCanceledRow();
            });

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-success-reread", "rcpt-cancel-success-reread", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkSucceededAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(1, "success handling should re-read cancel state before MarkSucceeded");

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-cancel-success-reread", "rcpt-cancel-success-reread", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_succeeded_when_job_reclaimed_to_pending_before_success_assignment()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        Mock<IBackgroundJobResultBlobAccessor> blobs = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-reclaimed-pending", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaimed-pending",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 3,
                State = "Running",
            };
        }

        BackgroundJobRow BuildPendingReclaimedRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaimed-pending",
                WorkUnitJson = workJson,
                RetryCount = 1,
                MaxRetries = 3,
                State = "Pending",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                return new BackgroundJobFile("report.docx", "application/octet-stream", []);
            });

        blobs
            .Setup(b => b.UploadAsync("job-reclaimed-pending", It.IsAny<BackgroundJobFile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("blob-name");

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(blobs.Object);
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-reclaimed-pending",
            "rcpt-reclaimed-pending",
            "job-reclaimed-pending",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls == 1 ? BuildRunningRow() : BuildPendingReclaimedRow();
            });

        queueClient.Setup(q => q.DeleteMessageAsync("msg-reclaimed-pending", "rcpt-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkSucceededAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.DeleteMessageAsync("msg-reclaimed-pending", "rcpt-reclaimed-pending", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_job_reclaimed_to_pending_before_invalid_payload_assignment()
    {
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IServiceScopeFactory> scopeFactory = new();
        int getAsyncCalls = 0;

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory.Object,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "bad-reclaimed-pending",
            "rcpt-bad-reclaimed-pending",
            "job-bad-reclaimed-pending",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        BackgroundJobRow runningRow = new()
        {
            JobId = "job-bad-reclaimed-pending",
            WorkUnitJson = "   ",
            RetryCount = 0,
            MaxRetries = 3,
            State = "Running",
        };

        BackgroundJobRow pendingRow = new()
        {
            JobId = "job-bad-reclaimed-pending",
            WorkUnitJson = "   ",
            RetryCount = 1,
            MaxRetries = 3,
            State = "Pending",
        };

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-bad-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, runningRow));

        repo.Setup(r => r.GetAsync("job-bad-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls <= 3 ? runningRow : pendingRow;
            });

        queueClient.Setup(q => q.DeleteMessageAsync("bad-reclaimed-pending", "rcpt-bad-reclaimed-pending", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await Task.Delay(150);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(
            q => q.DeleteMessageAsync("bad-reclaimed-pending", "rcpt-bad-reclaimed-pending", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_mark_failed_terminal_when_cancel_visible_before_exhausted_retry_terminal_assignment()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-exhausted-terminal", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-exhausted-terminal",
                WorkUnitJson = workJson,
                RetryCount = 1,
                MaxRetries = 1,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-exhausted-terminal",
                WorkUnitJson = workJson,
                RetryCount = 1,
                MaxRetries = 1,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed after retries exhausted");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-exhausted-terminal",
            "rcpt-cancel-exhausted-terminal",
            "job-cancel-exhausted-terminal",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-exhausted-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-exhausted-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls < 3 ? BuildRunningRow() : BuildCanceledRow();
            });

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-exhausted-terminal", "rcpt-cancel-exhausted-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(300, CancellationToken.None);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        getAsyncCalls.Should().BeGreaterThan(2, "exhausted-retry terminal failure should re-read cancel state before MarkFailedTerminal");

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_enqueue_retry_when_cancel_visible_on_final_notification_check()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-cancel-capacity-terminal", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-capacity-terminal",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildCanceledRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-cancel-capacity-terminal",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Canceled",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before capacity terminal");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = 1,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-cancel-capacity-terminal",
            "rcpt-cancel-capacity-terminal",
            "job-cancel-capacity-terminal",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-cancel-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-cancel-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls < 5 ? BuildRunningRow() : BuildCanceledRow();
            });

        repo.Setup(r => r.MarkPendingRetryAsync("job-cancel-capacity-terminal", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-cancel-capacity-terminal", "rcpt-cancel-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(3500, CancellationToken.None);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        queueClient.Verify(q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        getAsyncCalls.Should().BeGreaterThan(4, "the final notification check should observe the cancellation");

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_fail_job_when_pending_on_final_notification_check()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-reclaimed-capacity-terminal", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        int getAsyncCalls = 0;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaimed-capacity-terminal",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildPendingReclaimedRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaimed-capacity-terminal",
                WorkUnitJson = workJson,
                RetryCount = 1,
                MaxRetries = 2,
                State = "Pending",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("export failed before capacity terminal");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
            MaxPendingJobs = 1,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-reclaimed-capacity-terminal",
            "rcpt-reclaimed-capacity-terminal",
            "job-reclaimed-capacity-terminal",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                {
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());
                }

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-reclaimed-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-reclaimed-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                getAsyncCalls++;

                return getAsyncCalls < 5 ? BuildRunningRow() : BuildPendingReclaimedRow();
            });

        repo.Setup(r => r.MarkPendingRetryAsync("job-reclaimed-capacity-terminal", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        queueClient.Setup(q => q.DeleteMessageAsync("msg-reclaimed-capacity-terminal", "rcpt-reclaimed-capacity-terminal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult(true);
        await Task.Delay(3500, CancellationToken.None);

        repo.Verify(
            r => r.MarkFailedTerminalAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_send_retry_when_mark_pending_retry_noops_after_watchdog_reclaim()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-reclaim-during-retry", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        bool retryUpdateAttempted = false;

        BackgroundJobRow BuildRunningRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaim-during-retry",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = "Running",
            };
        }

        BackgroundJobRow BuildPendingRow()
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaim-during-retry",
                WorkUnitJson = workJson,
                RetryCount = 1,
                MaxRetries = 2,
                State = "Pending",
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("stale worker failed after watchdog reclaimed during retry update");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-reclaim-during-retry",
            "rcpt-reclaim-during-retry",
            "job-reclaim-during-retry",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-reclaim-during-retry", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRunningRow()));

        repo.Setup(r => r.GetAsync("job-reclaim-during-retry", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => retryUpdateAttempted ? BuildPendingRow() : BuildRunningRow());

        repo.Setup(r => r.MarkPendingRetryAsync("job-reclaim-during-retry", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => retryUpdateAttempted = true)
            .ReturnsAsync(false);

        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        queueClient.Setup(q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response<SendReceipt>>());

        queueClient.Setup(q => q.DeleteMessageAsync("msg-reclaim-during-retry", "rcpt-reclaim-during-retry", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);

        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            release.TrySetResult(true);
            await Task.Delay(500, CancellationToken.None);

            repo.Verify(
                r => r.MarkPendingRetryAsync(
                    "job-reclaim-during-retry",
                    1,
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            queueClient.Verify(
                q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
        finally
        {
            release.TrySetResult(true);
            await sut.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ProcessOneMessageAsync_does_not_schedule_retry_when_watchdog_reclaims_job_before_failure()
    {
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<QueueClient> queueClient = new();
        Mock<IBackgroundJobRepository> repo = new();
        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(
                new AnalysisReportDocxJobPayload { RunId = "run-reclaimed-failure", IncludeDiagram = false },
                "report.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));

        BackgroundJobRow BuildRow(string state)
        {
            return new BackgroundJobRow
            {
                JobId = "job-reclaimed-failure",
                WorkUnitJson = workJson,
                RetryCount = 0,
                MaxRetries = 2,
                State = state,
            };
        }

        executor
            .Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .Returns(async (BackgroundJobWorkUnit _, CancellationToken ct) =>
            {
                started.TrySetResult(true);
                await release.Task.WaitAsync(ct);

                throw new InvalidOperationException("stale worker failed after watchdog reclaim");
            });

        ServiceCollection serviceCollection = new();
        serviceCollection.AddSingleton<IBackgroundJobWorkUnitExecutor>(executor.Object);
        serviceCollection.AddSingleton(Mock.Of<IBackgroundJobResultBlobAccessor>());
        using ServiceProvider provider = serviceCollection.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        BackgroundJobsOptions backgroundJobsOptions = new()
        {
            ProcessorReceiveBatchSize = 1,
            ProcessorIdlePollMilliseconds = 10,
        };

        BackgroundJobQueueProcessorHostedService sut = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queueClient.Object,
            repo.Object,
            scopeFactory,
            new OperationCancellationRegistry(),
            Options.Create(backgroundJobsOptions));

        using CancellationTokenSource cts = new();
        int pulls = 0;
        QueueMessage queueMessage = QueuesModelFactory.QueueMessage(
            "msg-reclaimed-failure",
            "rcpt-reclaimed-failure",
            "job-reclaimed-failure",
            1);

        queueClient.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        queueClient.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                pulls++;

                if (pulls == 1)
                    return Azure.Response.FromValue(new[] { queueMessage }, Mock.Of<Azure.Response>());

                cts.Cancel();

                throw new OperationCanceledException(cts.Token);
            });

        repo.Setup(r => r.TryPrepareQueuedJobAsync("job-reclaimed-failure", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, BuildRow("Running")));
        repo.Setup(r => r.GetAsync("job-reclaimed-failure", It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildRow("Pending"));
        repo.Setup(r => r.MarkPendingRetryAsync("job-reclaimed-failure", 1, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repo.Setup(r => r.CountNonTerminalAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        queueClient.Setup(q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response<SendReceipt>>());
        queueClient.Setup(q => q.DeleteMessageAsync("msg-reclaimed-failure", "rcpt-reclaimed-failure", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Azure.Response>());

        await sut.StartAsync(CancellationToken.None);

        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            release.TrySetResult(true);
            await Task.Delay(1500, CancellationToken.None);

            repo.Verify(
                r => r.MarkPendingRetryAsync(
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
            queueClient.Verify(
                q => q.SendMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
        finally
        {
            release.TrySetResult(true);
            await sut.StopAsync(CancellationToken.None);
        }
    }

    [Theory]
    [InlineData(null, 750, 10_000)]
    [InlineData(5_000, 750, 5_000)]
    [InlineData(100, 750, 750)]
    [InlineData(120_000, 750, 60_000)]
    public void ResolveMaxIdlePollMilliseconds_clamps_optional_ceiling(
        int? configuredMax,
        int baseIdleMs,
        int expected)
    {
        int actual = BackgroundJobQueueProcessorHostedService.ResolveMaxIdlePollMilliseconds(
            configuredMax,
            baseIdleMs);

        actual.Should().Be(expected);
    }
}
