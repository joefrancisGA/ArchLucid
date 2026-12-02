using ArchLucid.Core.Configuration;
using ArchLucid.Host.Core.Jobs;
using ArchLucid.Persistence.Telemetry;

using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Composition.Tests.Jobs;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FirstTenantFunnelArchivalArchLucidJobTests
{
    [Fact]
    public void Name_is_canonical_first_tenant_funnel_archival_slug()
    {
        Mock<IServiceScopeFactory> scopeFactory = new();
        Mock<IOptionsMonitor<FirstTenantFunnelOptions>> options = new();
        options.Setup(m => m.CurrentValue).Returns(new FirstTenantFunnelOptions { PerTenantEmission = false });

        FirstTenantFunnelArchivalArchLucidJob job = new(
            scopeFactory.Object,
            options.Object,
            NullLogger<FirstTenantFunnelArchivalArchLucidJob>.Instance);

        job.Name.Should().Be(ArchLucidJobNames.FirstTenantFunnelArchival);
    }

    [Fact]
    public async Task RunOnceAsync_returns_success_when_per_tenant_emission_off()
    {
        Mock<IFirstTenantFunnelArchivalBatchStore> store = new();
        store
            .Setup(s => s.TakeRowsOlderThanAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FirstTenantFunnelArchiveRow>());

        ServiceCollection services = new();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton(store.Object);
        services.AddOptions<ArchLucidRetentionOptions>();

        await using ServiceProvider provider = services.BuildServiceProvider();

        Mock<IServiceScope> scope = new();
        scope.Setup(s => s.ServiceProvider).Returns(provider);
        scope.Setup(s => s.Dispose());

        Mock<IServiceScopeFactory> scopeFactory = new(MockBehavior.Strict);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scope.Object);

        Mock<IOptionsMonitor<FirstTenantFunnelOptions>> options = new();
        options.Setup(m => m.CurrentValue).Returns(new FirstTenantFunnelOptions { PerTenantEmission = false });

        FirstTenantFunnelArchivalArchLucidJob job = new(
            scopeFactory.Object,
            options.Object,
            NullLogger<FirstTenantFunnelArchivalArchLucidJob>.Instance);

        int code = await job.RunOnceAsync(CancellationToken.None);

        code.Should().Be(ArchLucidJobExitCodes.Success);
        store.Verify(
            s => s.TakeRowsOlderThanAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task RunOnceAsync_observes_blob_upload_result_before_deleting_source_rows(
        bool uploadFails, bool callerCancels)
    {
        using CancellationTokenSource cancellation = new();
        Mock<IFirstTenantFunnelArchivalBatchStore> store = new();
        store.Setup(s => s.TakeRowsOlderThanAsync(It.IsAny<int>(), It.IsAny<int>(), cancellation.Token))
            .ReturnsAsync(new[] { new FirstTenantFunnelArchiveRow { EventId = 41, EventName = "onboarding" } });

        Mock<BlobClient> blob = new();
        blob.Setup(b => b.Uri).Returns(new Uri("https://example.invalid/funnel-archive/batch"));
        blob.Setup(b => b.UploadAsync(It.IsAny<BinaryData>(), true, cancellation.Token))
            .Returns(() =>
            {
                if (callerCancels)
                {
                    cancellation.Cancel();
                    return Task.FromCanceled<Response<BlobContentInfo>>(cancellation.Token);
                }

                if (uploadFails)
                    return Task.FromException<Response<BlobContentInfo>>(new InvalidOperationException("upload failed"));

                return Task.FromResult(Mock.Of<Response<BlobContentInfo>>());
            });

        Mock<BlobContainerClient> container = new();
        container.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns(blob.Object);
        Mock<BlobServiceClient> blobService = new();
        blobService.Setup(s => s.GetBlobContainerClient("funnel-archive")).Returns(container.Object);

        ServiceCollection services = new();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton(store.Object);
        services.AddSingleton(blobService.Object);
        await using ServiceProvider provider = services.BuildServiceProvider();

        Mock<IOptionsMonitor<FirstTenantFunnelOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new FirstTenantFunnelOptions { PerTenantEmission = true });
        FirstTenantFunnelArchivalArchLucidJob job = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            options.Object,
            NullLogger<FirstTenantFunnelArchivalArchLucidJob>.Instance);

        if (callerCancels)
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => job.RunOnceAsync(cancellation.Token));
        }
        else
        {
            int code = await job.RunOnceAsync(cancellation.Token);
            code.Should().Be(uploadFails ? ArchLucidJobExitCodes.JobFailure : ArchLucidJobExitCodes.Success);
        }

        store.Verify(s => s.DeleteByEventIdsAsync(
                It.Is<IReadOnlyList<long>>(ids => ids.Count == 1 && ids[0] == 41), cancellation.Token),
            uploadFails || callerCancels ? Times.Never() : Times.Once());
        blob.Verify(b => b.UploadAsync(It.IsAny<BinaryData>(), true, cancellation.Token), Times.Once);
    }
}
