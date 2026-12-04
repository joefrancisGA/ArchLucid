using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowPilotPathDispositionServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid SnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid PathId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task SaveAsync_then_TryGetLatestAsync_round_trips_disposition()
    {
        ScopeContext scope = CreateScope();
        InMemoryPathRepository paths = CreateSamplePathRepository();
        InMemoryAuditRepository auditRepository = new();
        SecureNowPilotPathDispositionService sut = CreateSut(paths, auditRepository);

        SecureNowPilotPathDispositionSaveResult saved = await sut.SaveAsync(
            scope,
            PathId,
            new SecureNowPilotPathDispositionWriteRequest
            {
                Outcome = "Stop",
                Rationale = "Pilot scope ended.",
            },
            "sponsor-actor",
            CancellationToken.None);

        saved.Succeeded.Should().BeTrue();
        saved.Disposition.Should().NotBeNull();
        saved.Disposition!.Outcome.Should().Be("Stop");
        saved.Disposition.Rationale.Should().Be("Pilot scope ended.");

        SecureNowPilotPathDispositionResponse? latest =
            await sut.TryGetLatestAsync(scope, PathId, CancellationToken.None);

        latest.Should().NotBeNull();
        latest!.Outcome.Should().Be("Stop");
        latest.Rationale.Should().Be("Pilot scope ended.");
        latest.RecordedUtc.Kind.Should().Be(DateTimeKind.Utc);
        latest.RecordedUtc.Should().Be(saved.Disposition.RecordedUtc);
    }

    [Theory]
    [InlineData("2026-11-15T12:00:00Z")]
    [InlineData("2026-11-15T07:00:00-05:00")]
    [InlineData("2026-11-15T12:00:00")]
    public async Task TryGetLatestAsync_normalizes_stored_timestamp_to_utc(string recordedUtc)
    {
        InMemoryAuditRepository auditRepository = new();
        SecureNowPilotPathDispositionService sut = CreateSut(CreateSamplePathRepository(), auditRepository);
        DateTime expected = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);

        await auditRepository.AppendAsync(new AuditEvent
        {
            EventType = AuditEventTypes.SecureNowPilotPathDispositionRecorded,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            OccurredUtc = expected.AddSeconds(3),
            DataJson = JsonSerializer.Serialize(new
            {
                pathId = PathId,
                outcome = "Extend",
                rationale = "Continue pilot.",
                recordedUtc,
            }),
        }, CancellationToken.None);

        SecureNowPilotPathDispositionResponse? latest = await sut.TryGetLatestAsync(CreateScope(), PathId);

        latest.Should().NotBeNull();
        latest!.RecordedUtc.Kind.Should().Be(DateTimeKind.Utc);
        latest.RecordedUtc.Should().Be(expected);
    }

    [Fact]
    public async Task TryGetLatestAsync_returns_latest_matching_path_only()
    {
        ScopeContext scope = CreateScope();
        InMemoryPathRepository paths = CreateSamplePathRepository();
        InMemoryAuditRepository auditRepository = new();
        SecureNowPilotPathDispositionService sut = CreateSut(paths, auditRepository);

        await sut.SaveAsync(
            scope,
            PathId,
            new SecureNowPilotPathDispositionWriteRequest { Outcome = "Extend", Rationale = "Need more time." },
            "sponsor-actor",
            CancellationToken.None);
        await sut.SaveAsync(
            scope,
            PathId,
            new SecureNowPilotPathDispositionWriteRequest { Outcome = "Stop", Rationale = "Final stop." },
            "sponsor-actor",
            CancellationToken.None);

        SecureNowPilotPathDispositionResponse? latest =
            await sut.TryGetLatestAsync(scope, PathId, CancellationToken.None);

        latest.Should().NotBeNull();
        latest!.Outcome.Should().Be("Stop");
        latest.Rationale.Should().Be("Final stop.");
    }

    [Theory]
    [InlineData("42")]
    [InlineData("\"not-a-timestamp\"")]
    public async Task TryGetLatestAsync_uses_audit_utc_when_stored_timestamp_is_invalid(string recordedUtcJson)
    {
        InMemoryAuditRepository auditRepository = new();
        SecureNowPilotPathDispositionService sut = CreateSut(CreateSamplePathRepository(), auditRepository);
        DateTime expected = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
        using JsonDocument recorded = JsonDocument.Parse(recordedUtcJson);

        await auditRepository.AppendAsync(new AuditEvent
        {
            EventType = AuditEventTypes.SecureNowPilotPathDispositionRecorded,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            OccurredUtc = DateTime.SpecifyKind(expected, DateTimeKind.Unspecified),
            DataJson = JsonSerializer.Serialize(new
            {
                pathId = PathId,
                outcome = "Stop",
                rationale = "Pilot scope ended.",
                recordedUtc = recorded.RootElement,
            }),
        }, CancellationToken.None);

        SecureNowPilotPathDispositionResponse? latest = await sut.TryGetLatestAsync(CreateScope(), PathId);

        latest.Should().NotBeNull();
        latest!.RecordedUtc.Kind.Should().Be(DateTimeKind.Utc);
        latest.RecordedUtc.Should().Be(expected);
    }

    [Fact]
    public async Task TryGetLatestAsync_crosses_a_full_page_of_other_paths_at_the_same_time()
    {
        InMemoryAuditRepository auditRepository = new();
        SecureNowPilotPathDispositionService sut = CreateSut(CreateSamplePathRepository(), auditRepository);
        DateTime occurredUtc = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
        Guid otherPathId = Guid.NewGuid();

        for (int index = 1; index <= 501; index++)
        {
            Guid pathId = index == 1 ? PathId : otherPathId;
            await auditRepository.AppendAsync(new AuditEvent
            {
                EventId = new Guid(index, 0, 0, new byte[8]),
                OccurredUtc = occurredUtc,
                EventType = AuditEventTypes.SecureNowPilotPathDispositionRecorded,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                DataJson = JsonSerializer.Serialize(new { pathId, outcome = "Stop", rationale = "Pilot scope ended." }),
            }, CancellationToken.None);
        }

        SecureNowPilotPathDispositionResponse? latest = await sut.TryGetLatestAsync(CreateScope(), PathId);

        latest.Should().NotBeNull();
        latest!.PathId.Should().Be(PathId);
        latest.Outcome.Should().Be("Stop");
    }

    [Fact]
    public async Task SaveAsync_rejects_invalid_outcome()
    {
        ScopeContext scope = CreateScope();
        SecureNowPilotPathDispositionService sut =
            CreateSut(CreateSamplePathRepository(), new InMemoryAuditRepository());

        SecureNowPilotPathDispositionSaveResult result = await sut.SaveAsync(
            scope,
            PathId,
            new SecureNowPilotPathDispositionWriteRequest { Outcome = "Maybe", Rationale = "Unclear." },
            "sponsor-actor",
            CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Proceed");
    }

    [Fact]
    public async Task SaveAsync_does_not_report_success_when_required_audit_write_fails()
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit storage unavailable"));
        SecureNowPilotPathDispositionService sut =
            new(CreateSamplePathRepository(), auditService.Object, new InMemoryAuditRepository(), NullLogger<SecureNowPilotPathDispositionService>.Instance);

        Func<Task> act = async () =>
            await sut.SaveAsync(
                CreateScope(),
                PathId,
                new SecureNowPilotPathDispositionWriteRequest
                {
                    Outcome = "Stop",
                    Rationale = "Controlled pilot concluded.",
                },
                "sponsor-actor",
                CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
    }

    private static SecureNowPilotPathDispositionService CreateSut(
        InMemoryPathRepository paths,
        InMemoryAuditRepository auditRepository)
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns<AuditEvent, CancellationToken>((auditEvent, ct) => auditRepository.AppendAsync(auditEvent, ct));

        return new SecureNowPilotPathDispositionService(paths, auditService.Object, auditRepository, NullLogger<SecureNowPilotPathDispositionService>.Instance);
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static InMemoryPathRepository CreateSamplePathRepository()
    {
        InMemoryPathRepository repository = new();
        DateTime utcNow = DateTime.UtcNow;
        List<SecurityEvidencePathHopRecord> hops =
        [
            new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(),
                PathId = PathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = "principal:user",
                ToNodeId = "resource:sa1",
                EdgeType = GraphEdgeTypes.CanRead,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Probable,
                EvidenceReference = "test",
            },
        ];

        SecurityEvidencePathRecord header = new()
        {
            PathId = PathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = SnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Probable,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        repository.StoredPaths[PathId] = validated.Path;
        repository.StoredHops[PathId] = validated.Hops.ToList();

        return repository;
    }

    private sealed class InMemoryPathRepository : ISecurityEvidencePathRepository
    {
        public Dictionary<Guid, SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public Dictionary<Guid, List<SecurityEvidencePathHopRecord>> StoredHops { get; } = [];

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (!StoredPaths.TryGetValue(pathId, out SecurityEvidencePathRecord? path) || path.TenantId != tenantId)
            {
                return Task.FromResult<SecurityEvidencePathRecord?>(null);
            }

            return Task.FromResult<SecurityEvidencePathRecord?>(path);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default)
            => Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (!StoredHops.TryGetValue(pathId, out List<SecurityEvidencePathHopRecord>? hops))
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>(hops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new SecurityEvidencePathInsertResult { PathId = pathHeader.PathId, Created = true });

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)>(([], 0));

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([]);
    }
}
