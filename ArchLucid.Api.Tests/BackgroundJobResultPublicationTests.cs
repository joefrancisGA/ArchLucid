using ArchLucid.Application.Jobs;
using ArchLucid.Application.Operations;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Jobs;
using ArchLucid.Persistence.Data.Repositories;

using Azure;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BackgroundJobResultPublicationTests
{
    [Theory]
    [InlineData("canceled-after-upload", false, true)]
    [InlineData("canceled-during-publication", true, true)]
    [InlineData("retry-reclaimed", false, true)]
    [InlineData("publication-won", true, false)]
    [InlineData("publication-ack-lost", true, false)]
    [InlineData("cleanup-failed", false, true)]
    public async Task Worker_discards_only_its_unpublished_result(
        string scenario, bool triesPublication, bool deletesUpload)
    {
        const string jobId = "job-1";
        const string blobName = "job-1/attempts/attempt-1/result.docx";
        const string fileName = "report.docx";
        const string contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
        const int retryCount = 1;
        string state = "Running";
        int currentRetryCount = retryCount;
        string? publishedBlob = null;
        BackgroundJobFile file = new(fileName, contentType, [1]);
        string workJson = BackgroundJobWorkUnitJson.Serialize(
            new AnalysisReportDocxWorkUnit(new AnalysisReportDocxJobPayload { RunId = "run-1" }, fileName, contentType));

        BackgroundJobRow ReadRow() => new()
        {
            JobId = jobId,
            WorkUnitJson = workJson,
            State = state,
            RetryCount = currentRetryCount,
            MaxRetries = 3,
            ResultBlobName = publishedBlob,
        };

        Mock<IBackgroundJobRepository> repository = new();
        repository.Setup(r => r.TryPrepareQueuedJobAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueuedBackgroundJobPrepareResult(true, false, false, ReadRow()));
        repository.Setup(r => r.GetAsync(jobId, It.IsAny<CancellationToken>())).ReturnsAsync(ReadRow);
        repository.Setup(r => r.MarkSucceededAsync(jobId, retryCount, blobName, fileName, contentType, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                if (scenario == "canceled-during-publication")
                {
                    state = "Canceled";
                    return false;
                }

                state = "Succeeded";
                publishedBlob = blobName;

                if (scenario == "publication-ack-lost")
                    throw new IOException("SQL acknowledged neither success nor failure to the worker.");

                return true;
            });

        Mock<IBackgroundJobWorkUnitExecutor> executor = new();
        executor.Setup(e => e.ExecuteAsync(It.IsAny<BackgroundJobWorkUnit>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(file);
        Mock<IBackgroundJobResultBlobAccessor> blobs = new();
        blobs.Setup(b => b.UploadAsync(jobId, file, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                if (scenario is "canceled-after-upload" or "cleanup-failed")
                    state = "Canceled";
                if (scenario == "retry-reclaimed")
                    currentRetryCount++;

                return blobName;
            });
        blobs.Setup(b => b.DeleteIfExistsAsync(blobName, It.IsAny<CancellationToken>()))
            .Returns(() => scenario == "cleanup-failed"
                ? Task.FromException(new IOException("Result storage is temporarily unavailable."))
                : Task.CompletedTask);

        ServiceCollection services = new();
        services.AddSingleton(executor.Object);
        services.AddSingleton(blobs.Object);
        await using ServiceProvider provider = services.BuildServiceProvider();

        Mock<QueueClient> queue = new();
        QueueMessage message = QueuesModelFactory.QueueMessage("msg", "receipt", jobId, 1);
        TaskCompletionSource<bool> acknowledged = new(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Setup(q => q.CreateIfNotExistsAsync(It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Response>());
        int receives = 0;
        queue.Setup(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .Returns(async (int _, TimeSpan? _, CancellationToken token) =>
            {
                if (Interlocked.Increment(ref receives) == 1)
                    return Response.FromValue(new[] { message }, Mock.Of<Response>());

                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                throw new InvalidOperationException("Idle receive should end with host cancellation.");
            });
        queue.Setup(q => q.DeleteMessageAsync("msg", "receipt", It.IsAny<CancellationToken>()))
            .Callback(() => acknowledged.TrySetResult(true))
            .ReturnsAsync(Mock.Of<Response>());

        await using BackgroundJobQueueProcessorHostedService worker = new(
            NullLogger<BackgroundJobQueueProcessorHostedService>.Instance,
            queue.Object,
            repository.Object,
            provider.GetRequiredService<IServiceScopeFactory>(),
            new OperationCancellationRegistry(),
            Options.Create(new BackgroundJobsOptions { ProcessorReceiveBatchSize = 1 }));

        await worker.StartAsync(CancellationToken.None);
        await acknowledged.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        repository.Verify(r => r.MarkSucceededAsync(jobId, retryCount, blobName, fileName, contentType, It.IsAny<CancellationToken>()),
            triesPublication ? Times.Once() : Times.Never());
        blobs.Verify(b => b.DeleteIfExistsAsync(blobName, It.IsAny<CancellationToken>()),
            deletesUpload ? Times.Once() : Times.Never());
        blobs.Verify(b => b.DeleteIfExistsAsync(It.Is<string>(name => name != blobName), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.MarkPendingRetryAsync(jobId, It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.MarkFailedTerminalAsync(jobId, It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(deletesUpload ? null : blobName, publishedBlob);
    }
}
