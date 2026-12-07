using ArchLucid.Application.Governance.FindingDisposition;
using ArchLucid.Application.InfraEvidence.SecurityDeclaredConnections;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityDeclaredConnectionServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid FromCloudResourceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ToCloudResourceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task CreateAsync_rejects_when_active_duplicate_exists()
    {
        DateTime utcNow = DateTime.UtcNow;
        InMemorySecurityDeclaredConnectionRepository repository = new();
        repository.Records.Add(CreateActiveConnection(Guid.NewGuid(), utcNow.AddDays(10)));

        SecurityDeclaredConnectionService sut = CreateSut(repository);

        SecurityDeclaredConnectionCreateResult result = await sut.CreateAsync(
            CreateScope(),
            CreateValidCreateRequest(utcNow));

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("active declared connection");
    }

    [Fact]
    public async Task CreateAsync_persists_valid_connection()
    {
        DateTime utcNow = DateTime.UtcNow;
        InMemorySecurityDeclaredConnectionRepository repository = new();
        SecurityDeclaredConnectionService sut = CreateSut(repository);

        SecurityDeclaredConnectionCreateResult result = await sut.CreateAsync(
            CreateScope(),
            CreateValidCreateRequest(utcNow));

        result.Succeeded.Should().BeTrue();
        result.ConnectionId.Should().NotBeNull();
        repository.Records.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateAsync_same_connection_in_other_project_does_not_block_current_project()
    {
        DateTime utcNow = DateTime.UtcNow;
        InMemorySecurityDeclaredConnectionRepository repository = new();
        repository.Records.Add(CreateActiveConnection(
            Guid.NewGuid(),
            utcNow.AddDays(10),
            Guid.Parse("11111111-2222-3333-4444-555555555555")));

        SecurityDeclaredConnectionService sut = CreateSut(repository);

        SecurityDeclaredConnectionCreateResult result =
            await sut.CreateAsync(CreateScope(), CreateValidCreateRequest(utcNow));

        result.Succeeded.Should().BeTrue();
        repository.Records.Should().HaveCount(2);
    }

    [Fact]
    public async Task RenewAsync_rejects_expired_connection_before_sweep_updates_status()
    {
        DateTime utcNow = DateTime.UtcNow;
        Guid connectionId = Guid.NewGuid();
        InMemorySecurityDeclaredConnectionRepository repository = new();
        repository.Records.Add(CreateActiveConnection(connectionId, utcNow.AddMinutes(-5)));
        SecurityDeclaredConnectionService sut = CreateSut(repository);

        SecurityDeclaredConnectionRenewResult result = await sut.RenewAsync(
            CreateScope(),
            connectionId,
            new SecurityDeclaredConnectionRenewRequest
            {
                ExpirationUtc = utcNow.AddDays(10),
                RenewedByActorKey = "requester",
                ApprovedByActorKey = "approver",
            });

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Only active declared connections can be renewed.");
        repository.Records.Single().ExpirationUtc.Should().Be(utcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task ListAsync_excludes_same_tenant_rows_from_other_project()
    {
        DateTime utcNow = DateTime.UtcNow;
        InMemorySecurityDeclaredConnectionRepository repository = new();
        SecurityDeclaredConnectionRecord local = CreateActiveConnection(Guid.NewGuid(), utcNow.AddDays(10));
        SecurityDeclaredConnectionRecord foreign = CreateActiveConnection(
            Guid.NewGuid(),
            utcNow.AddDays(10),
            Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"));
        repository.Records.AddRange([local, foreign]);

        SecurityDeclaredConnectionService sut = CreateSut(repository);
        IReadOnlyList<SecurityDeclaredConnectionRecord> rows = await sut.ListAsync(CreateScope());

        rows.Should().ContainSingle();
        rows[0].ConnectionId.Should().Be(local.ConnectionId);
    }

    private static SecurityDeclaredConnectionService CreateSut(
        InMemorySecurityDeclaredConnectionRepository repository)
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> unitOfWorkFactory = new();
        unitOfWorkFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        return new SecurityDeclaredConnectionService(
            repository,
            auditService.Object,
            unitOfWorkFactory.Object,
            NullLogger<SecurityDeclaredConnectionService>.Instance);
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static SecurityDeclaredConnectionCreateRequest CreateValidCreateRequest(DateTime utcNow) =>
        new()
        {
            FromCloudResourceId = FromCloudResourceId,
            ToCloudResourceId = ToCloudResourceId,
            RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = utcNow.AddDays(30),
            RequestedByActorKey = "requester",
            ApprovedByActorKey = "approver",
        };

    private static SecurityDeclaredConnectionRecord CreateActiveConnection(
        Guid connectionId,
        DateTime expirationUtc,
        Guid? projectId = null) =>
        new()
        {
            ConnectionId = connectionId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = projectId ?? ProjectId,
            FromCloudResourceId = FromCloudResourceId,
            ToCloudResourceId = ToCloudResourceId,
            RelationshipType = SecurityDeclaredConnectionRelationshipType.ConnectsTo,
            Rationale = new string('x', FindingDispositionValidation.MinimumRationaleLength),
            ExpirationUtc = expirationUtc,
            Status = SecurityDeclaredConnectionStatus.Active,
            RequestedByActorKey = "requester",
            ApprovedByActorKey = "approver",
            PayloadHashSha256 = [],
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private sealed class InMemorySecurityDeclaredConnectionRepository : ISecurityDeclaredConnectionRepository
    {
        public List<SecurityDeclaredConnectionRecord> Records { get; } = [];

        public Task<bool> TryInsertActiveAsync(
            SecurityDeclaredConnectionRecord record,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            lock (Records)
            {
                if (Records.Any(existing => existing.TenantId == record.TenantId
                    && existing.WorkspaceId == record.WorkspaceId
                    && existing.ProjectId == record.ProjectId
                    && existing.FromCloudResourceId == record.FromCloudResourceId
                    && existing.ToCloudResourceId == record.ToCloudResourceId
                    && existing.RelationshipType == record.RelationshipType
                    && existing.Status == SecurityDeclaredConnectionStatus.Active
                    && existing.ExpirationUtc > record.CreatedUtc))
                {
                    return Task.FromResult(false);
                }

                Records.Add(record);
                return Task.FromResult(true);
            }
        }

        public Task<SecurityDeclaredConnectionRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid connectionId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Records.FirstOrDefault(record =>
                record.TenantId == tenantId && record.ConnectionId == connectionId));

        public Task<IReadOnlyList<SecurityDeclaredConnectionRecord>> ListByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityDeclaredConnectionRecord>>(
                Records.Where(record => record.TenantId == tenantId).ToList());

        public Task<SecurityDeclaredConnectionRecord?> TryGetActiveDuplicateAsync(
            Guid tenantId,
            Guid fromCloudResourceId,
            Guid toCloudResourceId,
            SecurityDeclaredConnectionRelationshipType relationshipType,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Records.FirstOrDefault(record =>
                record.TenantId == tenantId
                && record.FromCloudResourceId == fromCloudResourceId
                && record.ToCloudResourceId == toCloudResourceId
                && record.RelationshipType == relationshipType
                && record.Status == SecurityDeclaredConnectionStatus.Active
                && record.ExpirationUtc > asOfUtc));

        public Task<IReadOnlyList<SecurityDeclaredConnectionRecord>> ListActiveByTenantAsync(
            Guid tenantId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityDeclaredConnectionRecord>>(
                Records.Where(record =>
                    record.TenantId == tenantId
                    && record.Status == SecurityDeclaredConnectionStatus.Active
                    && record.ExpirationUtc > asOfUtc).ToList());

        public Task<IReadOnlyList<SecurityDeclaredConnectionRecord>> MarkExpiredAsync(
            Guid tenantId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityDeclaredConnectionRecord>>([]);

        public Task<bool> MarkExpiryProcessedAsync(
            Guid tenantId,
            Guid connectionId,
            DateTime processedUtc,
            CancellationToken cancellationToken = default)
        {
            lock (Records)
            {
                int index = Records.FindIndex(record =>
                    record.TenantId == tenantId && record.ConnectionId == connectionId);

                if (index < 0)
                    return Task.FromResult(false);

                SecurityDeclaredConnectionRecord current = Records[index];
                if (current.ExpiryProcessedUtc is not null)
                    return Task.FromResult(false);

                Records[index] = new SecurityDeclaredConnectionRecord
                {
                    ConnectionId = current.ConnectionId,
                    TenantId = current.TenantId,
                    WorkspaceId = current.WorkspaceId,
                    ProjectId = current.ProjectId,
                    FromCloudResourceId = current.FromCloudResourceId,
                    ToCloudResourceId = current.ToCloudResourceId,
                    RelationshipType = current.RelationshipType,
                    Rationale = current.Rationale,
                    EvidenceReference = current.EvidenceReference,
                    ExpirationUtc = current.ExpirationUtc,
                    Status = current.Status,
                    RequestedByActorKey = current.RequestedByActorKey,
                    ApprovedByActorKey = current.ApprovedByActorKey,
                    PayloadHashSha256 = current.PayloadHashSha256,
                    ExpiryProcessedUtc = processedUtc,
                    CreatedUtc = current.CreatedUtc,
                    UpdatedUtc = processedUtc,
                    RevokedUtc = current.RevokedUtc,
                    RevokedByActorKey = current.RevokedByActorKey,
                };
                return Task.FromResult(true);
            }
        }

        public Task RevokeAsync(
            Guid tenantId,
            Guid connectionId,
            string revokedByActorKey,
            DateTime revokedUtc,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateRenewalAsync(
            SecurityDeclaredConnectionRecord record,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
