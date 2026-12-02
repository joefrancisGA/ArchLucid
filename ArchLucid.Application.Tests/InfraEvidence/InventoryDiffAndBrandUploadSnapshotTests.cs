using ArchLucid.Application.InfraEvidence.Branding;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryDiffAndBrandUploadSnapshotTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Diff_fallback_does_not_fetch_when_no_rows_can_match(bool missingDiffId)
    {
        DeferredDiffRepository repository = new();
        repository.Complete([]);
        IAzureInventoryDiffRepository port = repository;
        Guid diffId = missingDiffId ? Guid.Empty : Guid.NewGuid();
        Guid[] resourceIds = missingDiffId ? [Guid.NewGuid()] : [Guid.Empty, Guid.Empty];

        var results = await port.ListChangesByDiffIdAndCloudResourceIdsAsync(
            new ScopeContext(), diffId, resourceIds, CancellationToken.None);

        Assert.Empty(results);
        Assert.Equal(0, repository.Reads);
    }

    [Fact]
    public async Task Diff_fallback_filters_using_the_selection_at_call_time()
    {
        DeferredDiffRepository repository = new();
        IAzureInventoryDiffRepository port = repository;
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        List<Guid> selection = [first];

        var pending = port.ListChangesByDiffIdAndCloudResourceIdsAsync(
            new ScopeContext(), Guid.NewGuid(), selection, CancellationToken.None);
        Assert.Equal(1, repository.Reads);

        selection[0] = second;
        repository.Complete(
            [
                new AzureInventoryChangeRecord { CloudResourceId = first },
                new AzureInventoryChangeRecord { CloudResourceId = second },
            ]);

        Assert.Equal(first, Assert.Single(await pending).CloudResourceId);
    }

    [Fact]
    public async Task Brand_upload_retains_a_single_payload_through_the_deferred_store_write()
    {
        byte[] initial = "<svg xmlns=\"http://www.w3.org/2000/svg\"><title>Sample</title></svg>"u8.ToArray();
        byte[] expected = initial.ToArray();
        DeferredBrandStore store = new();
        BrandAssetService service = new(new InMemoryBrandAssetRepository(), store);

        Task<BrandAssetUploadResult> pending = service.UploadAsync(
            new ScopeContext { TenantId = Guid.NewGuid() },
            new BrandAssetUploadRequest { OriginalFileName = "logo.svg", AssetBytes = initial },
            CancellationToken.None);
        Assert.NotNull(store.PendingBytes);

        Array.Clear(initial);
        store.Complete();

        BrandAssetUploadResult upload = await pending;
        Assert.True(upload.Succeeded);
        Assert.NotNull(upload.Asset);
        Assert.Equal(expected, store.StoredBytes);
        Assert.Equal(BrandAssetChecksumHasher.ComputeSha256(expected), upload.Asset.ChecksumSha256);
    }

    private sealed class DeferredBrandStore : ITenantBrandAssetBlobStore
    {
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public byte[]? PendingBytes { get; private set; }

        public byte[]? StoredBytes { get; private set; }

        public void Complete() => _completion.SetResult();

        public async Task<string> WriteAsync(
            Guid assetId, string fileExtension, string mimeType, byte[] assetBytes, CancellationToken cancellationToken)
        {
            PendingBytes = assetBytes;
            await _completion.Task.WaitAsync(cancellationToken);
            StoredBytes = assetBytes.ToArray();
            return "sample/logo.svg";
        }

        public Task<byte[]?> TryReadAsync(string storageReference, CancellationToken cancellationToken) =>
            Task.FromResult(StoredBytes);
    }

    private sealed class DeferredDiffRepository : IAzureInventoryDiffRepository
    {
        private readonly TaskCompletionSource<IReadOnlyList<AzureInventoryChangeRecord>> _result =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Reads { get; private set; }

        public void Complete(IReadOnlyList<AzureInventoryChangeRecord> rows) => _result.SetResult(rows);

        public Task<IReadOnlyList<AzureInventoryChangeRecord>> ListChangesByDiffIdAsync(
            ScopeContext scope, Guid diffId, CancellationToken cancellationToken = default)
        {
            Reads++;
            return _result.Task.WaitAsync(cancellationToken);
        }

        public Task<AzureInventoryDiffSummaryRecord?> TryGetByDiffIdAsync(
            ScopeContext scope, Guid diffId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AzureInventoryDiffSummaryRecord?> TryGetBySnapshotPairAsync(
            ScopeContext scope, Guid snapshotAId, Guid snapshotBId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AzureInventoryDiffPersistResult> InsertDiffAsync(
            ScopeContext scope, AzureInventoryDiffPersistRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AzureInventoryDiffSummaryRecord>> ListDiffsBySnapshotIdAsync(
            ScopeContext scope, Guid snapshotId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<AzureInventoryChangeRecord> Items, int TotalCount)> ListChangesByDiffIdPagedAsync(
            ScopeContext scope, Guid diffId, int page, int pageSize, Guid? cloudResourceId = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
