using System.Text.Json;

using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;
using Xunit;

namespace ArchLucid.Application.Tests.Orchestration.Pipeline;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingsIntegrationEventPublishingTests
{
    private static readonly Guid RunId = Guid.Parse("5182466f-b3d2-432c-b7fd-018a6bfc133b");
    private static readonly Guid SnapshotId = Guid.Parse("65f64796-715e-47e5-9a00-ee48264b1859");
    private static readonly Guid ArchitectureId = Guid.Parse("15d1ef1f-0482-4a29-995a-c6d3f332f80c");
    private static readonly Guid ManifestId = Guid.Parse("23f6c91f-a5dc-4bea-b57d-80d38ff656e6");
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("3a9b0d59-122d-46af-bf7e-1761bafbceef"),
        WorkspaceId = Guid.Parse("d2db462b-b64b-4ef7-bc5d-43e8fb489a13"),
        ProjectId = Guid.Parse("42848cc3-1de8-4c99-85d2-6a958fe5752e"),
    };

    private const string EventType = "com.archlucid.findings.high-severity.captured.v1";
    private const string VerifiedHash = "sha256:verified-test-hash";
    private readonly Mock<IAuthorityQueryService> _query = new(MockBehavior.Strict);
    private readonly Mock<IManifestHashService> _hash = new(MockBehavior.Strict);
    private readonly Mock<IIntegrationEventOutboxRepository> _outbox = new(MockBehavior.Strict);
    private readonly Mock<IIntegrationEventPublisher> _publisher = new(MockBehavior.Strict);
    private readonly List<byte[]> _events = [];

    public FindingsIntegrationEventPublishingTests()
    {
        _outbox.Setup(x => x.EnqueueAsync(
                RunId, EventType, $"{RunId:D}:{SnapshotId:D}:{EventType}",
                It.IsAny<ReadOnlyMemory<byte>>(), Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId,
                It.IsAny<CancellationToken>()))
            .Callback((Guid? _, string _, string? _, ReadOnlyMemory<byte> json, Guid _, Guid _, Guid _, CancellationToken _) =>
                _events.Add(json.ToArray()))
            .Returns(Task.CompletedTask);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PreDecisionSnapshot_EnqueuesWithoutManifestLookup(bool emptyManifestId)
    {
        _query.Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto());

        await PublishAsync(emptyManifestId ? Guid.Empty : null, Finding("first", FindingSeverity.Error));

        using JsonDocument json = JsonDocument.Parse(Assert.Single(_events));
        Assert.False(json.RootElement.TryGetProperty("manifestHash", out _));
        _query.VerifyNoOtherCalls();
        _hash.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MixedFindings_CountMatchesSerializedRows()
    {
        SetupExistingManifest(VerifiedHash, VerifiedHash);

        await PublishAsync(ManifestId,
            Finding(" valid/id ", FindingSeverity.Error),
            Finding("second", FindingSeverity.Critical),
            Finding("   ", FindingSeverity.Critical),
            Finding("low", FindingSeverity.Warning));

        using JsonDocument json = JsonDocument.Parse(Assert.Single(_events));
        JsonElement body = json.RootElement;
        JsonElement rows = body.GetProperty("findings");
        Assert.Equal(2, body.GetProperty("highSeverityCount").GetInt32());
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("valid/id", rows[0].GetProperty("findingId").GetString());
        Assert.Equal(
            $"https://example.test/architecture/architectures/{ArchitectureId:D}/reviews/{RunId:D}/findings/valid%2Fid",
            rows[0].GetProperty("deepLinkUrl").GetString());
        Assert.Equal("second", rows[1].GetProperty("findingId").GetString());
        Assert.Equal(VerifiedHash, body.GetProperty("manifestHash").GetString());
    }

    [Fact]
    public async Task NoPublishableRows_SkipsManifestLookupAndOutbox()
    {
        SetupExistingManifest(VerifiedHash, VerifiedHash);

        await PublishAsync(ManifestId, Finding("", FindingSeverity.Critical), Finding("low", FindingSeverity.Info));

        Assert.Empty(_events);
        _query.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExistingManifestHashMismatch_DoesNotPublish()
    {
        SetupExistingManifest("sha256:recorded-test-hash", "sha256:different-recomputed-test-hash");

        await Assert.ThrowsAsync<ConflictException>(
            () => PublishAsync(ManifestId, Finding("first", FindingSeverity.Error)));

        Assert.Empty(_events);
    }

    [Fact]
    public async Task MissingLinkedManifest_DoesNotPublish()
    {
        _query.Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto());

        await Assert.ThrowsAsync<ConflictException>(
            () => PublishAsync(ManifestId, Finding("first", FindingSeverity.Error)));

        Assert.Empty(_events);
    }

    private void SetupExistingManifest(string recorded, string verified)
    {
        ManifestDocument model = new() { ManifestHash = recorded };
        _query.Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = model });
        _hash.Setup(x => x.ComputeHash(model)).Returns(verified);
    }

    private static Finding Finding(string id, FindingSeverity severity) =>
        new() { FindingId = id, Severity = severity, Title = "Synthetic test finding", Category = "Test" };

    private Task PublishAsync(Guid? goldenManifestId, params Finding[] findings)
    {
        Mock<IOptionsMonitor<IntegrationEventsOptions>> options = new(MockBehavior.Strict);
        options.SetupGet(x => x.CurrentValue).Returns(new IntegrationEventsOptions { TransactionalOutboxEnabled = true });

        return FindingsIntegrationEventPublishing.TryPublishHighSeverityCapturedAsync(
            _outbox.Object,
            _publisher.Object,
            options.Object,
            NullLogger.Instance,
            new FindingsSnapshot { RunId = RunId, FindingsSnapshotId = SnapshotId, Findings = [..findings] },
            Scope,
            _query.Object,
            _hash.Object,
            "https://example.test/",
            ArchitectureId,
            goldenManifestId,
            connection: null,
            transaction: null,
            CancellationToken.None);
    }
}
