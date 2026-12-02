using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.AuditEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class AuditEvidenceSnapshotCollectionServiceTests
{
    [Theory]
    [InlineData("Disabled", false, true, false)]
    [InlineData("Enabled", false, true, false)]
    [InlineData("Disabled", true, false, false)]
    [InlineData("Unrecognized", false, false, false)]
    [InlineData("Disabled", false, true, true)]
    public async Task TryCollectSnapshotAsync_second_collection_seals_only_an_attributable_receipt(
        string setting, bool redacted, bool hasReceipt, bool includeStorageReceipts)
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid frameworkId = Guid.NewGuid();
        Guid inventorySnapshotId = Guid.NewGuid();
        Guid requirementId = Guid.NewGuid();

        InMemoryAuditAssessmentRepository assessmentRepository = new();
        InMemoryAuditFrameworkRepository frameworkRepository = new(frameworkId, scope.TenantId);
        InMemoryInventorySnapshotRepository inventoryRepository = new(inventorySnapshotId);
        InMemoryAuditEvidenceRequirementRepository requirementRepository = new(frameworkId, scope.TenantId, requirementId);
        InMemoryAuditEvidenceSnapshotRepository snapshotRepository = new();

        AuditEvidenceSelectorRegistry selectorRegistry = AuditEvidenceSelectionServiceTestsSupport.BuildRegistry();

        AuditEvidenceSelectionService selectionService = new(
            inventoryRepository,
            requirementRepository,
            selectorRegistry,
            NullLogger<AuditEvidenceSelectionService>.Instance);

        AuditEvidenceSnapshotCollectionService service = new(
            new ProjectScopedAuditAssessmentRepositoryAdapter(assessmentRepository),
            frameworkRepository,
            inventoryRepository,
            selectionService,
            selectorRegistry,
            new ProjectScopedAuditEvidenceSnapshotRepositoryAdapter(snapshotRepository),
            NullLogger<AuditEvidenceSnapshotCollectionService>.Instance);

        AuditAssessmentCreateResult assessmentResult = await service.TryCreateAssessmentAsync(
            scope,
            frameworkId,
            "auditor@example.com",
            ["sub-1"],
            null,
            null);

        assessmentResult.Succeeded.Should().BeTrue();
        Guid assessmentId = assessmentResult.AssessmentId!.Value;

        AuditEvidenceSnapshotCollectionResult first = await service.TryCollectSnapshotAsync(
            scope,
            assessmentId,
            [inventorySnapshotId]);

        first.Succeeded.Should().BeTrue();
        Guid oldId = first.AuditEvidenceSnapshotId!.Value;
        byte[] archived = await BuildZipAsync(oldId);
        string archivedText = ReadAutomatedEvidence(archived);
        string historicalHash = Convert.ToHexString(first.EvidenceHashSha256!);
        inventoryRepository.PublicNetworkSetting = setting;
        inventoryRepository.RedactPublicNetworkSetting = redacted;
        inventoryRepository.MinimumTlsSetting = includeStorageReceipts ? "TLS1_1" : null;
        inventoryRepository.SharedKeySetting = includeStorageReceipts ? "false" : null;
        AuditEvidenceSnapshotCollectionResult second = await service.TryCollectSnapshotAsync(
            scope,
            assessmentId,
            [inventorySnapshotId]);

        first.Succeeded.Should().BeTrue();
        second.Succeeded.Should().BeTrue();
        second.AuditEvidenceSnapshotId.Should().NotBeNull();
        first.AuditEvidenceSnapshotId.Should().NotBeNull();
        second.AuditEvidenceSnapshotId!.Value.Should().NotBe(first.AuditEvidenceSnapshotId!.Value);

        IReadOnlyList<AuditEvidenceSnapshotHeaderRecord> snapshots =
            await snapshotRepository.ListByAssessmentAsync(scope.TenantId, assessmentId);

        snapshots.Should().HaveCount(2);
        var currentItems = await snapshotRepository.ListItemsAsync(scope.TenantId, second.AuditEvidenceSnapshotId.Value);
        currentItems.Should().ContainSingle();
        AuditEvidenceSnapshotHasher.ComputeRootHash(currentItems).Should().Equal(second.EvidenceHashSha256!);
        var historicalItems = await snapshotRepository.ListItemsAsync(scope.TenantId, oldId);
        Convert.ToHexString(AuditEvidenceSnapshotHasher.ComputeRootHash(historicalItems)).Should().Be(historicalHash);
        ReadAutomatedEvidence(await BuildZipAsync(oldId)).Should().Be(archivedText);
        archivedText.Should().NotContain("Independent deterministic verification");

        using var archivedZip = new ZipArchive(new MemoryStream(archived));
        Assert.DoesNotContain(archivedZip.Entries,
            entry => entry.FullName.EndsWith("/Verification-Provenance.json", StringComparison.Ordinal));
        byte[] currentZip = await BuildZipAsync(second.AuditEvidenceSnapshotId.Value);
        string currentText = ReadAutomatedEvidence(currentZip);
        using var archive = new ZipArchive(new MemoryStream(currentZip));
        var provenance = archive.Entries.SingleOrDefault(entry => entry.FullName.EndsWith("/Verification-Provenance.json", StringComparison.Ordinal));
        if (hasReceipt)
        {
            Assert.NotNull(provenance);
            using var receiptStream = new MemoryStream();
            using (Stream entryStream = provenance.Open())
                entryStream.CopyTo(receiptStream);
            byte[] receiptBytes = receiptStream.ToArray();
            using var document = JsonDocument.Parse(receiptBytes);
            document.RootElement.GetProperty("schemaVersion").GetInt32().Should().Be(1);
            var receipts = document.RootElement.GetProperty("verificationRecords").EnumerateArray().ToArray();
            receipts.Should().HaveCount(includeStorageReceipts ? 3 : 1);
            var values = receipts.ToDictionary(item => item.GetProperty("propertyKey").GetString()!,
                item => item.GetProperty("observedValue").GetString());
            values["publicNetworkAccess"].Should().Be(setting);
            if (includeStorageReceipts)
            {
                values["minimumTlsVersion"].Should().Be("1.1");
                values["allowSharedKeyAccess"].Should().Be("false");
            }
            foreach (var item in receipts)
            {
                item.GetProperty("subjectId").GetGuid().Should().Be(currentItems[0].EvidenceRowId);
                item.GetProperty("evidenceSnapshotId").GetGuid().Should().Be(inventorySnapshotId);
                item.GetProperty("projectId").GetGuid().Should().Be(scope.ProjectId);
            }
            using var hashesStream = archive.Entries.Single(entry => entry.FullName.EndsWith("/Evidence-Hashes.json", StringComparison.Ordinal)).Open();
            using var hashes = JsonDocument.Parse(hashesStream);
            var hashedEntry = hashes.RootElement.GetProperty("files").EnumerateArray()
                .Single(item => item.GetProperty("path").GetString() == provenance.FullName);
            hashedEntry.GetProperty("sha256").GetString().Should().Be(Convert.ToHexString(SHA256.HashData(receiptBytes)));
        }
        else
        {
            provenance.Should().BeNull();
            currentItems[0].VerificationProvenanceJson.Should().BeNull();
        }
        if (hasReceipt)
        {
            currentText.Should().Contain("Independent deterministic verification (azure-inventory-public-network-access/1)")
                .And.Contain(inventorySnapshotId.ToString("D"))
                .And.Contain(inventoryRepository.ResourceRowId.ToString("D"))
                .And.Contain($"{scope.TenantId:D} / {scope.WorkspaceId:D} / {scope.ProjectId:D}")
                .And.Contain($"Captured {inventoryRepository.CapturedUtc:O}")
                .And.Contain($"publicNetworkAccess={setting}")
                .And.Contain("does not establish network reachability or live state");
        }
        else
            currentText.Should().NotContain("Independent deterministic verification");

        async Task<byte[]> BuildZipAsync(Guid id)
        {
            var header = await snapshotRepository.TryGetHeaderAsync(scope.TenantId, id);
            Assert.NotNull(header);
            var framework = await frameworkRepository.TryGetByIdAsync(scope.TenantId, frameworkId);
            Assert.NotNull(framework);
            var assessment = await assessmentRepository.TryGetByIdAsync(scope.TenantId, assessmentId);
            Assert.NotNull(assessment);
            var requirements = await requirementRepository.ListByFrameworkIdAsync(scope.TenantId, frameworkId);
            AuditEvidencePackageProjectionContext projection = new()
            {
                Assessment = assessment, Framework = framework, SnapshotHeader = header,
                Requirements = requirements,
                Controls = [new() { ControlId = requirements.Single().ControlId, ControlNumber = "INV-1", Title = "Inventory" }],
                SnapshotItems = await snapshotRepository.ListItemsAsync(scope.TenantId, id),
                ReadinessSummary = new(),
            };
            return AuditEvidencePackageZipBuilder.BuildZip(AuditEvidencePackageProjectionBuilder.BuildEntries(projection),
                new AuditEvidencePackageCollectionManifest
                {
                    RootFolder = $"ARC-AMPE-{assessmentId:N}", AssessmentId = assessmentId, AuditEvidenceSnapshotId = id,
                    ExportedUtc = header.CollectionCompletedUtc,
                    SnapshotRootHashSha256 = Convert.ToHexString(header.EvidenceHashSha256),
                }).ZipBytes;
        }

        static string ReadAutomatedEvidence(byte[] zip)
        {
            using var archive = new ZipArchive(new MemoryStream(zip));
            var entry = Assert.Single(archive.Entries, row => row.FullName.EndsWith("/Automated-Evidence.md", StringComparison.Ordinal));
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }
    }

    [Fact]
    public async Task ListSnapshotsAsync_baseline_mode_returns_named_snapshot_only()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid assessmentId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();

        InMemoryAuditEvidenceSnapshotRepository snapshotRepository = new();
        InMemoryAuditAssessmentRepository assessmentRepository = new();

        await assessmentRepository.InsertAsync(new AuditAssessmentRecord
        {
            AssessmentId = assessmentId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FrameworkId = Guid.NewGuid(),
            FrameworkVersion = "1.0",
            Status = AuditAssessmentStatus.Complete,
            RequestedBy = "auditor@example.com",
            CreatedUtc = DateTime.UtcNow,
        });

        await snapshotRepository.InsertSnapshotInScopeAsync(scope.ToProjectScopeKey(), new AuditEvidenceSnapshotPersistRequest
        {
            Header = new AuditEvidenceSnapshotHeaderRecord
            {
                AuditEvidenceSnapshotId = snapshotId,
                AssessmentId = assessmentId,
                TenantId = scope.TenantId,
                EvidenceHashSha256 = [1, 2, 3],
                CollectionStartedUtc = DateTime.UtcNow,
                CollectionCompletedUtc = DateTime.UtcNow,
                CreatedUtc = DateTime.UtcNow,
            },
            Items = [],
        });

        await snapshotRepository.InsertBaselineInScopeAsync(scope.ToProjectScopeKey(), new AuditEvidenceBaselineRecord
        {
            BaselineId = Guid.NewGuid(),
            AssessmentId = assessmentId,
            AuditEvidenceSnapshotId = snapshotId,
            TenantId = scope.TenantId,
            Name = "period-open",
            DesignatedBy = "auditor@example.com",
            DesignatedUtc = DateTime.UtcNow,
        });

        AuditEvidenceSnapshotQueryService queryService = new(
            new ProjectScopedAuditAssessmentRepositoryAdapter(assessmentRepository),
            new ProjectScopedAuditEvidenceSnapshotRepositoryAdapter(snapshotRepository));

        IReadOnlyList<AuditEvidenceSnapshotHeaderRecord> baselineSnapshots =
            await queryService.ListSnapshotsAsync(scope, assessmentId, AuditEvidenceReadMode.Baseline, "period-open");

        baselineSnapshots.Should().ContainSingle();
        baselineSnapshots[0].AuditEvidenceSnapshotId.Should().Be(snapshotId);

        // A matching tenant and assessment id must not permit a different project
        // to read this baseline or its evidence snapshot.
        ScopeContext otherProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };
        IReadOnlyList<AuditEvidenceSnapshotHeaderRecord> crossProject =
            await queryService.ListSnapshotsAsync(
                otherProject,
                assessmentId,
                AuditEvidenceReadMode.Baseline,
                "period-open");
        crossProject.Should().BeEmpty();
    }

    internal sealed class InMemoryAuditAssessmentRepository : IAuditAssessmentRepository
    {
        private readonly Dictionary<Guid, AuditAssessmentRecord> _assessments = new();

        public Task InsertAsync(AuditAssessmentRecord assessment, CancellationToken cancellationToken = default)
        {
            _assessments[assessment.AssessmentId] = assessment;
            return Task.CompletedTask;
        }

        public Task<AuditAssessmentRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
        {
            if (_assessments.TryGetValue(assessmentId, out AuditAssessmentRecord? assessment) && assessment.TenantId == tenantId)
                return Task.FromResult<AuditAssessmentRecord?>(assessment);

            return Task.FromResult<AuditAssessmentRecord?>(null);
        }

        public Task UpdateStatusAsync(
            Guid tenantId,
            Guid assessmentId,
            AuditAssessmentStatus status,
            CancellationToken cancellationToken = default)
        {
            if (_assessments.TryGetValue(assessmentId, out AuditAssessmentRecord? assessment) && assessment.TenantId == tenantId)
            {
                _assessments[assessmentId] = new AuditAssessmentRecord
                {
                    AssessmentId = assessment.AssessmentId,
                    TenantId = assessment.TenantId,
                    WorkspaceId = assessment.WorkspaceId,
                    ProjectId = assessment.ProjectId,
                    FrameworkId = assessment.FrameworkId,
                    FrameworkVersion = assessment.FrameworkVersion,
                    ScopeJson = assessment.ScopeJson,
                    PeriodStartUtc = assessment.PeriodStartUtc,
                    PeriodEndUtc = assessment.PeriodEndUtc,
                    Status = status,
                    RequestedBy = assessment.RequestedBy,
                    CreatedUtc = assessment.CreatedUtc,
                };
            }

            return Task.CompletedTask;
        }

        public Task UpdateStatusInScopeAsync(
            ProjectScopeKey scope,
            AuditAssessmentStatusMutation mutation,
            CancellationToken cancellationToken = default) =>
            UpdateStatusAsync(scope.TenantId, mutation.AssessmentId, mutation.Status, cancellationToken);

        public Task<IReadOnlyList<AuditAssessmentRecord>> ListActiveByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditAssessmentRecord>>(
                _assessments.Values
                    .Where(assessment => assessment.TenantId == tenantId && assessment.Status != AuditAssessmentStatus.Archived)
                    .ToList());
    }

    internal sealed class InMemoryAuditFrameworkRepository : IAuditFrameworkRepository
    {
        private readonly AuditFrameworkRecord _framework;

        public InMemoryAuditFrameworkRepository(Guid frameworkId, Guid tenantId)
        {
            _framework = new AuditFrameworkRecord
            {
                FrameworkId = frameworkId,
                TenantId = tenantId,
                Name = "EXAMPLE",
                Version = "2026.09.04-example",
                SourceReference = "synthetic-fixture://example",
                Status = AuditFrameworkStatus.Active,
                ContentHashSha256 = [9, 9, 9],
                SpecBlob = [1],
                CreatedUtc = DateTime.UtcNow,
            };
        }

        public Task<AuditFrameworkImportResult> ImportAsync(
            Guid tenantId,
            AuditFrameworkRecord framework,
            IReadOnlyList<AuditControlRecord> controls,
            IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string>> metadataByControlId,
            IReadOnlyList<AuditEvidenceRequirementRecord> requirements,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<AuditFrameworkRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid frameworkId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<AuditFrameworkRecord?>(
                _framework.FrameworkId == frameworkId && _framework.TenantId == tenantId ? _framework : null);

        public Task<IReadOnlyList<AuditControlRecord>> ListControlsAsync(
            Guid tenantId,
            Guid frameworkId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditControlRecord>>([]);
    }

    internal sealed class InMemoryInventorySnapshotRepository : IAzureInventorySnapshotRepository
    {
        private readonly Guid _snapshotId;
        private readonly Guid _resourceId = Guid.NewGuid();
        public Guid ResourceRowId { get; } = Guid.NewGuid();
        public DateTime CapturedUtc { get; } = DateTime.UtcNow.AddMinutes(-1);
        public string? PublicNetworkSetting { get; set; }
        public bool RedactPublicNetworkSetting { get; set; }
        public string? MinimumTlsSetting { get; set; }
        public string? SharedKeySetting { get; set; }

        public InMemoryInventorySnapshotRepository(Guid snapshotId) => _snapshotId = snapshotId;

        public Task<AzureInventorySnapshotRecord?> TryGetBySnapshotIdAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default)
        {
            if (snapshotId != _snapshotId)
                return Task.FromResult<AzureInventorySnapshotRecord?>(null);

            return Task.FromResult<AzureInventorySnapshotRecord?>(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                PackageId = Guid.NewGuid(),
                SubscriptionId = "sub-1",
                CollectorVersion = "1.0.0",
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                CapturedUtc = CapturedUtc,
                CreatedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow,
            });
        }

        public Task<AzureInventorySnapshotDetailReadModel?> TryGetCanonicalSnapshotDetailAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default) =>
            TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken);

        public Task<AzureInventorySnapshotDetailReadModel?> TryGetSnapshotDetailAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default)
        {
            if (snapshotId != _snapshotId)
                return Task.FromResult<AzureInventorySnapshotDetailReadModel?>(null);

            return Task.FromResult<AzureInventorySnapshotDetailReadModel?>(new AzureInventorySnapshotDetailReadModel
            {
                Header = new AzureInventorySnapshotRecord
                {
                    SnapshotId = snapshotId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    PackageId = Guid.NewGuid(),
                    SubscriptionId = "sub-1",
                },
                Resources =
                [
                    new AzureInventoryResourceRecord
                    {
                        ResourceRowId = ResourceRowId,
                        CloudResourceId = _resourceId,
                        AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
                        ResourceType = "Microsoft.Storage/storageAccounts",
                    },
                ],
            });
        }

        public Task<AzureInventorySnapshotRecord?> TryGetByPackageIdAsync(
            ScopeContext scope,
            Guid packageId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<AzureInventorySnapshotRecord?>(null);

        public Task<(IReadOnlyList<AzureInventoryResourceRecord> Resources, IReadOnlyList<AzureInventoryResourcePropertyReadModel> Properties)>
            ListResourcesAndPropertiesByCloudResourceIdsAsync(
                ScopeContext scope, Guid snapshotId, IReadOnlyList<Guid> cloudResourceIds, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<AzureInventoryResourceRecord> resources = snapshotId == _snapshotId && cloudResourceIds.Contains(_resourceId)
                ? [new() { ResourceRowId = ResourceRowId, CloudResourceId = _resourceId, SnapshotId = snapshotId,
                    TenantId = scope.TenantId, ResourceType = "Microsoft.Storage/storageAccounts" }]
                : [];
            List<AzureInventoryResourcePropertyReadModel> properties = [];
            if (PublicNetworkSetting is { } setting)
                properties.Add(new() { ResourceRowId = ResourceRowId, PropertyKey = "publicNetworkAccess",
                    PropertyValue = setting, IsRedacted = RedactPublicNetworkSetting });
            if (MinimumTlsSetting is { } tls)
                properties.Add(new() { ResourceRowId = ResourceRowId, PropertyKey = "minimumTlsVersion", PropertyValue = tls });
            if (SharedKeySetting is { } key)
                properties.Add(new() { ResourceRowId = ResourceRowId, PropertyKey = "allowSharedKeyAccess", PropertyValue = key });
            return Task.FromResult((resources, (IReadOnlyList<AzureInventoryResourcePropertyReadModel>)properties));
        }

        public Task InsertHeaderAsync(AzureInventorySnapshotRecord header, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task MaterializeSnapshotAsync(
            ScopeContext scope,
            Guid snapshotId,
            AzureInventorySnapshotMaterializeWriteRequest writeRequest,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Guid?> TryGetPriorMaterializedSnapshotIdAsync(
            ScopeContext scope,
            string subscriptionId,
            Guid newerSnapshotId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(null);

        public Task<(IReadOnlyList<AzureInventorySnapshotRecord> Items, int TotalCount)> ListSnapshotsAsync(
            ScopeContext scope,
            int page,
            int pageSize,
            string? subscriptionId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<AzureInventorySnapshotRecord>, int)>(([], 0));

        public Task<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?> ListResourcesBySnapshotIdPagedAsync(
            ScopeContext scope,
            Guid snapshotId,
            int page,
            int pageSize,
            Guid? cloudResourceId = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<AzureInventoryResourceRecord>, int)?>(null);

        public Task<AzureInventorySnapshotDeleteResult> TryDeleteSnapshotAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new AzureInventorySnapshotDeleteResult
            {
                Outcome = AzureInventorySnapshotDeleteOutcome.NotFound,
            });
    }

    internal sealed class InMemoryAuditEvidenceRequirementRepository : IAuditEvidenceRequirementRepository
    {
        private readonly List<AuditEvidenceRequirementRecord> _requirements;

        public InMemoryAuditEvidenceRequirementRepository(Guid frameworkId, Guid tenantId, Guid requirementId)
        {
            _requirements =
            [
                new AuditEvidenceRequirementRecord
                {
                    RequirementId = requirementId,
                    FrameworkId = frameworkId,
                    ControlId = Guid.NewGuid(),
                    TenantId = tenantId,
                    Name = "Inventory coverage",
                    EvidenceType = AuditEvidenceTypeNames.Inventory,
                },
            ];
        }

        public Task<IReadOnlyList<AuditEvidenceRequirementRecord>> ListByFrameworkIdAsync(
            Guid tenantId,
            Guid frameworkId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditEvidenceRequirementRecord>>(
                _requirements.Where(requirement => requirement.TenantId == tenantId && requirement.FrameworkId == frameworkId).ToList());

        public Task<IReadOnlyList<AuditEvidenceRequirementRecord>> ListByControlIdAsync(
            Guid tenantId,
            Guid controlId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditEvidenceRequirementRecord>>([]);
    }

    internal sealed class InMemoryAuditEvidenceSnapshotRepository : IAuditEvidenceSnapshotRepository
    {
        private readonly Dictionary<Guid, AuditEvidenceSnapshotHeaderRecord> _headers = new();
        private readonly Dictionary<Guid, List<AuditEvidenceSnapshotItemRecord>> _items = new();
        private readonly Dictionary<Guid, ProjectScopeKey> _snapshotScopes = new();
        private readonly List<AuditEvidenceBaselineRecord> _baselines = [];

        public Task InsertSnapshotInScopeAsync(
            ProjectScopeKey scope,
            AuditEvidenceSnapshotPersistRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Header.TenantId != scope.TenantId)
                throw new InvalidOperationException("Snapshot tenant does not match the project scope.");

            _snapshotScopes[request.Header.AuditEvidenceSnapshotId] = scope;
            return InsertSnapshotAsync(request, cancellationToken);
        }

        public Task InsertSnapshotAsync(AuditEvidenceSnapshotPersistRequest request, CancellationToken cancellationToken = default)
        {
            _headers[request.Header.AuditEvidenceSnapshotId] = request.Header;
            _items[request.Header.AuditEvidenceSnapshotId] = request.Items.ToList();
            return Task.CompletedTask;
        }

        public Task<AuditEvidenceSnapshotHeaderRecord?> TryGetHeaderAsync(
            Guid tenantId,
            Guid auditEvidenceSnapshotId,
            CancellationToken cancellationToken = default)
        {
            if (_headers.TryGetValue(auditEvidenceSnapshotId, out AuditEvidenceSnapshotHeaderRecord? header)
                && header.TenantId == tenantId)
            {
                return Task.FromResult<AuditEvidenceSnapshotHeaderRecord?>(header);
            }

            return Task.FromResult<AuditEvidenceSnapshotHeaderRecord?>(null);
        }

        public Task<AuditEvidenceSnapshotHeaderRecord?> TryGetHeaderInScopeAsync(
            ProjectScopeKey scope,
            Guid auditEvidenceSnapshotId,
            CancellationToken cancellationToken = default)
        {
            if (!_snapshotScopes.TryGetValue(auditEvidenceSnapshotId, out ProjectScopeKey? storedScope)
                || storedScope != scope)
            {
                return Task.FromResult<AuditEvidenceSnapshotHeaderRecord?>(null);
            }

            return TryGetHeaderAsync(scope.TenantId, auditEvidenceSnapshotId, cancellationToken);
        }

        public Task<IReadOnlyList<AuditEvidenceSnapshotItemRecord>> ListItemsAsync(
            Guid tenantId,
            Guid auditEvidenceSnapshotId,
            CancellationToken cancellationToken = default)
        {
            if (_items.TryGetValue(auditEvidenceSnapshotId, out List<AuditEvidenceSnapshotItemRecord>? items))
                return Task.FromResult<IReadOnlyList<AuditEvidenceSnapshotItemRecord>>(items);

            return Task.FromResult<IReadOnlyList<AuditEvidenceSnapshotItemRecord>>([]);
        }

        public Task<IReadOnlyList<AuditEvidenceSnapshotHeaderRecord>> ListByAssessmentAsync(
            Guid tenantId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<AuditEvidenceSnapshotHeaderRecord> snapshots = _headers.Values
                .Where(header => header.TenantId == tenantId && header.AssessmentId == assessmentId)
                .OrderByDescending(header => header.CollectionCompletedUtc)
                .ToList();

            return Task.FromResult(snapshots);
        }

        public Task InsertBaselineAsync(AuditEvidenceBaselineRecord baseline, CancellationToken cancellationToken = default)
        {
            _baselines.Add(baseline);
            return Task.CompletedTask;
        }

        public Task InsertBaselineInScopeAsync(
            ProjectScopeKey scope,
            AuditEvidenceBaselineRecord baseline,
            CancellationToken cancellationToken = default)
        {
            if (baseline.TenantId != scope.TenantId
                || !_snapshotScopes.TryGetValue(baseline.AuditEvidenceSnapshotId, out ProjectScopeKey? storedScope)
                || storedScope != scope)
            {
                throw new InvalidOperationException("Baseline snapshot does not belong to the project scope.");
            }

            return InsertBaselineAsync(baseline, cancellationToken);
        }

        public Task<AuditEvidenceBaselineRecord?> TryGetBaselineByNameInScopeAsync(
            ProjectScopeKey scope,
            Guid assessmentId,
            string baselineName,
            CancellationToken cancellationToken = default)
        {
            AuditEvidenceBaselineRecord? baseline = _baselines.FirstOrDefault(row =>
                row.TenantId == scope.TenantId
                && row.AssessmentId == assessmentId
                && string.Equals(row.Name, baselineName, StringComparison.Ordinal)
                && _snapshotScopes.TryGetValue(row.AuditEvidenceSnapshotId, out ProjectScopeKey? storedScope)
                && storedScope == scope);

            return Task.FromResult(baseline);
        }

        public Task<AuditEvidenceBaselineRecord?> TryGetBaselineByNameAsync(
            Guid tenantId,
            Guid assessmentId,
            string baselineName,
            CancellationToken cancellationToken = default)
        {
            AuditEvidenceBaselineRecord? baseline = _baselines.FirstOrDefault(
                row => row.TenantId == tenantId
                    && row.AssessmentId == assessmentId
                    && string.Equals(row.Name, baselineName, StringComparison.Ordinal));

            return Task.FromResult(baseline);
        }

        public Task UpdateItemFreshnessAsync(
            Guid tenantId,
            Guid auditEvidenceSnapshotId,
            IReadOnlyList<AuditEvidenceFreshnessItemUpdate> updates,
            CancellationToken cancellationToken = default)
        {
            if (!_items.TryGetValue(auditEvidenceSnapshotId, out List<AuditEvidenceSnapshotItemRecord>? items))
                return Task.CompletedTask;

            foreach (AuditEvidenceFreshnessItemUpdate update in updates)
            {
                int index = items.FindIndex(item => item.EvidenceRowId == update.EvidenceRowId);

                if (index < 0)
                    continue;

                AuditEvidenceSnapshotItemRecord existing = items[index];
                items[index] = CopyItemWithFreshness(existing, update.FreshnessStatus);
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditEvidenceSnapshotLineageContextRecord>> ListLineageContextsByCloudResourceIdAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int take,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditEvidenceSnapshotLineageContextRecord>>([]);

        private static AuditEvidenceSnapshotItemRecord CopyItemWithFreshness(
            AuditEvidenceSnapshotItemRecord source,
            AuditEvidenceFreshnessStatus freshnessStatus) =>
            new()
            {
                EvidenceRowId = source.EvidenceRowId,
                AuditEvidenceSnapshotId = source.AuditEvidenceSnapshotId,
                RequirementId = source.RequirementId,
                TenantId = source.TenantId,
                CloudResourceId = source.CloudResourceId,
                AzureResourceId = source.AzureResourceId,
                EvidenceType = source.EvidenceType,
                CollectedUtc = source.CollectedUtc,
                CollectorVersion = source.CollectorVersion,
                NormalizedPointer = source.NormalizedPointer,
                RawPointer = source.RawPointer,
                EvidenceHashSha256 = source.EvidenceHashSha256,
                CollectionStatus = source.CollectionStatus,
                FreshnessStatus = freshnessStatus,
                Confidence = source.Confidence,
                Summary = source.Summary,
                ProvenanceKind = source.ProvenanceKind,
                SelectorVersion = source.SelectorVersion,
                AzureScope = source.AzureScope,
                ApiQueryId = source.ApiQueryId,
            };
    }
}

