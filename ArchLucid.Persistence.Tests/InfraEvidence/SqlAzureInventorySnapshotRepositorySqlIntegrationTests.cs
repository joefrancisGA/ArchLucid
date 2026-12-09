using System.Data.SqlTypes;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Tests.Support;

using Dapper;
using FluentAssertions;
using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlAzureInventorySnapshotRepositorySqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
  private static readonly Guid TenantId = Guid.Parse("e1e1e1e1-e1e1-e1e1-e1e1-e1e1e1e1e1e1");
  private static readonly Guid WorkspaceId = Guid.Parse("e2e2e2e2-e2e2-e2e2-e2e2-e2e2e2e2e2e2");
  private static readonly Guid ProjectA = Guid.Parse("e3e3e3e3-e3e3-e3e3-e3e3-e3e3e3e3e3e3");
  private static readonly Guid ProjectB = Guid.Parse("e4e4e4e4-e4e4-e4e4-e4e4-e4e4e4e4e4e4");

  [SkippableTheory]
  [InlineData(12_003L)]
  [InlineData(20_007L)]
  public async Task InsertHeader_preserves_fractional_capture_timestamp(long fractionalTicks)
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlAzureInventorySnapshotRepository snapshots = new(factory);
    ScopeContext scope = new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    Guid packageId = Guid.NewGuid();
    Guid snapshotId = Guid.NewGuid();
    DateTime captured = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc).AddTicks(fractionalTicks);

    await new SqlAzureExtractorPackageRepository(factory).InsertAsync(new AzureExtractorPackageRecord
    {
      PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
      CreatedUtc = captured, SchemaVersion = 1, OriginalFileName = "capture-precision.zip", ManifestJson = "{}",
      PackageBytes = [0x50, 0x4B],
    }, CancellationToken.None);
    await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
    {
      SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
      PackageId = packageId, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
      CapturedUtc = captured, CreatedUtc = captured, UpdatedUtc = captured,
    }, CancellationToken.None);

    // Compare with the input, not a timestamp read back from SQL and used as a new baseline.
    var persisted = await snapshots.TryGetBySnapshotIdAsync(scope, snapshotId, CancellationToken.None);
    persisted.Should().NotBeNull();
    persisted!.CapturedUtc.Should().Be(captured);
  }

  [SkippableFact]
  public async Task Duplicate_package_does_not_create_two_snapshots_and_foreign_project_is_isolated()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlAzureExtractorPackageRepository packageRepository = new(factory);
    SqlAzureInventorySnapshotRepository snapshotRepository = new(factory);

    Guid packageId = Guid.NewGuid();
    ScopeContext scopeA = new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectA };

    await packageRepository.InsertAsync(
      new AzureExtractorPackageRecord
      {
        PackageId = packageId,
        TenantId = TenantId,
        WorkspaceId = WorkspaceId,
        ProjectId = ProjectA,
        CreatedUtc = DateTime.UtcNow,
        SchemaVersion = 1,
        OriginalFileName = "inventory.zip",
        ManifestJson = "{}",
        PackageBytes = [0x50, 0x4B],
      },
      CancellationToken.None);

    DateTime utcNow = DateTime.UtcNow;
    AzureInventorySnapshotRecord header = new()
    {
      SnapshotId = Guid.NewGuid(),
      TenantId = TenantId,
      WorkspaceId = WorkspaceId,
      ProjectId = ProjectA,
      PackageId = packageId,
      CaptureStatus = AzureInventoryCaptureStatus.Pending,
      CreatedUtc = utcNow,
      UpdatedUtc = utcNow,
    };

    await snapshotRepository.InsertHeaderAsync(header, CancellationToken.None);

    Func<Task> duplicateInsert = () => snapshotRepository.InsertHeaderAsync(
      new AzureInventorySnapshotRecord
      {
        SnapshotId = Guid.NewGuid(),
        TenantId = header.TenantId,
        WorkspaceId = header.WorkspaceId,
        ProjectId = header.ProjectId,
        PackageId = header.PackageId,
        CaptureStatus = header.CaptureStatus,
        CreatedUtc = header.CreatedUtc,
        UpdatedUtc = header.UpdatedUtc,
      },
      CancellationToken.None);

    await duplicateInsert.Should().ThrowAsync<Exception>();

    ScopeContext scopeB = new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectB };

    AzureInventorySnapshotRecord? foreignLookup =
      await snapshotRepository.TryGetByPackageIdAsync(scopeB, packageId, CancellationToken.None);

    foreignLookup.Should().BeNull("snapshot headers are project-scoped.");

    const string hiddenId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity-a";
    const string visibleId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-a";
    Guid hiddenRowId = Guid.NewGuid();
    await snapshotRepository.MaterializeSnapshotAsync(scopeA, header.SnapshotId, new AzureInventorySnapshotMaterializeWriteRequest
    {
      CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
      ResourceCount = 2,
      RelationshipCount = 1,
      Resources =
      [
        new AzureInventoryResourceRecord { SnapshotId = header.SnapshotId, TenantId = TenantId, ResourceRowId = hiddenRowId, AzureResourceId = hiddenId, ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities" },
        new AzureInventoryResourceRecord { SnapshotId = header.SnapshotId, TenantId = TenantId, ResourceRowId = Guid.NewGuid(), AzureResourceId = visibleId, ResourceType = "Microsoft.Network/virtualNetworks" },
      ],
      Properties = Enumerable.Range(0, 1001).Select(index => new AzureInventoryResourcePropertyWrite
      {
        ResourceRowId = hiddenRowId, PropertyKey = $"property-{index}", PropertyValue = index % 2 == 0 ? null : $"value-{index}",
        IsRedacted = index % 3 == 0,
      }).ToList(),
      Relationships = [new AzureInventoryResourceRelationshipWrite { FromAzureResourceId = visibleId, ToAzureResourceId = hiddenId, RelationshipType = "contains", ProvenanceKind = ProvenanceKind.ObservedFact }],
    });
    AzureInventorySnapshotDetailReadModel? canonical = await snapshotRepository.TryGetCanonicalSnapshotDetailAsync(scopeA, header.SnapshotId);
    canonical!.Resources.Should().HaveCount(2);
    canonical.Properties.Should().HaveCount(1001);
    canonical.Properties.Should().OnlyContain(property => property.ResourceRowId == hiddenRowId && property.PropertyRowId != Guid.Empty);
    canonical.Properties.Select(property => property.PropertyRowId).Should().OnlyHaveUniqueItems();
    canonical.Properties.Single(property => property.PropertyKey == "property-0").PropertyValue.Should().BeNull();
    canonical.Properties.Single(property => property.PropertyKey == "property-1").PropertyValue.Should().Be("value-1");
    canonical.Properties.Single(property => property.PropertyKey == "property-3").IsRedacted.Should().BeTrue();
    canonical.Relationships.Should().ContainSingle();
    AzureInventorySnapshotDetailReadModel? visible = await snapshotRepository.TryGetSnapshotDetailAsync(scopeA, header.SnapshotId);
    visible!.Resources.Should().ContainSingle(resource => resource.AzureResourceId == visibleId);
    visible.Properties.Should().BeEmpty();
    visible.Relationships.Should().BeEmpty();
    (await snapshotRepository.TryGetCanonicalSnapshotDetailAsync(scopeB, header.SnapshotId)).Should().BeNull();
    (await snapshotRepository.TryGetSnapshotDetailAsync(scopeB, header.SnapshotId)).Should().BeNull();
    (await snapshotRepository.TryGetAdvisoryTerraformVisibleSnapshotAsync(scopeB, header.SnapshotId, CancellationToken.None))
      .Should().BeNull();
    (await snapshotRepository.TryGetPublicIpAssessmentInventoryAsync(scopeB, header.SnapshotId, CancellationToken.None))
      .Should().BeNull();

  }

  [SkippableFact]
  public async Task Empty_materialization_reports_a_missing_snapshot_header()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlAzureInventorySnapshotRepository repository = new(factory);
    ScopeContext scope = new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectA };

    Func<Task> materialize = () => repository.MaterializeSnapshotAsync(
      scope,
      Guid.NewGuid(),
      new AzureInventorySnapshotMaterializeWriteRequest { CaptureStatus = AzureInventoryCaptureStatus.Partial },
      CancellationToken.None);

    await materialize.Should().ThrowAsync<InvalidOperationException>()
      .WithMessage("Snapshot header was not found in the current scope.");
  }

  [SkippableFact]
  public async Task Drift_and_routing_slices_load_inventory_for_more_than_2100_ids()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlAzureExtractorPackageRepository packages = new(factory);
    SqlAzureInventorySnapshotRepository snapshots = new(factory);
    SqlAzureInventoryDiffRepository diffs = new(factory);
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    DateTime utcNow = DateTime.UtcNow;
    Guid priorId = await InsertSnapshotAsync();
    Guid currentId = await InsertSnapshotAsync();
    Guid[] cloudResourceIds = Enumerable.Range(0, 2101).Select(_ => Guid.NewGuid()).ToArray();
    List<AzureInventoryResourceRecord> resources = cloudResourceIds.Select((cloudResourceId, index) =>
      new AzureInventoryResourceRecord
      {
        ResourceRowId = Guid.NewGuid(),
        SnapshotId = priorId,
        TenantId = scope.TenantId,
        CloudResourceId = cloudResourceId,
        AzureResourceId = $"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/drift{index}",
        ResourceType = "Microsoft.Storage/storageAccounts",
      }).ToList();
    await snapshots.MaterializeSnapshotAsync(scope, priorId, new AzureInventorySnapshotMaterializeWriteRequest
    {
      CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
      ResourceCount = resources.Count,
      Resources = resources,
      Properties = resources.Select(resource => new AzureInventoryResourcePropertyWrite
      {
        ResourceRowId = resource.ResourceRowId,
        PropertyKey = "network",
        PropertyValue = "private",
      }).ToList(),
      Tags = resources.Select(resource => new AzureInventoryTagWrite
      {
        ResourceRowId = resource.ResourceRowId,
        TagKey = "owner",
        TagValue = "routing-test",
      }).ToList(),
    });

    Guid diffId = Guid.NewGuid();
    Guid changeId = Guid.NewGuid();
    string tiedChangePrefix = Guid.NewGuid().ToString("N")[..30];
    Guid[] tiedChangeIds = Enumerable.Range(1, 26)
      .Select(index => Guid.ParseExact($"{tiedChangePrefix}{index:x2}", "N"))
      .ToArray();
    await diffs.InsertDiffAsync(scope, new AzureInventoryDiffPersistRequest
    {
      DiffId = diffId,
      SnapshotAId = priorId,
      SnapshotBId = currentId,
      Summary = new AzureInventoryDiffSummaryRecord
      {
        DiffId = diffId,
        SnapshotAId = priorId,
        SnapshotBId = currentId,
        TotalChanges = 1 + tiedChangeIds.Length,
      },
      Changes =
      [
        new AzureInventoryChangeRecord
        {
          ChangeId = changeId,
          SnapshotAId = priorId,
          SnapshotBId = currentId,
          CloudResourceId = cloudResourceIds[^1],
          ChangeType = AzureInventoryChangeType.ResourceModified,
        },
        .. tiedChangeIds.Reverse().Select(id => new AzureInventoryChangeRecord
        {
          ChangeId = id,
          SnapshotAId = priorId,
          SnapshotBId = currentId,
          CloudResourceId = cloudResourceIds[^2],
          AzureResourceId = resources[^2].AzureResourceId,
          ChangeType = AzureInventoryChangeType.ResourceModified,
          Property = "sku",
        }),
      ],
    });

    IReadOnlyList<AzureInventoryChangeRecord> changes =
      await diffs.ListChangesByDiffIdAndCloudResourceIdsAsync(scope, diffId, cloudResourceIds);
    var (priorResources, priorProperties) =
      await snapshots.ListResourcesAndPropertiesByCloudResourceIdsAsync(scope, priorId, cloudResourceIds);

    changes.Where(change => change.CloudResourceId == cloudResourceIds[^1])
      .Should().ContainSingle().Which.ChangeId.Should().Be(changeId);
    IReadOnlyList<AzureInventoryChangeRecord> cappedChanges =
      await diffs.ListChangesByDiffAndCloudResourceAsync(scope, diffId, cloudResourceIds[^2], 25);
    cappedChanges.Select(change => change.ChangeId).Should().Equal(tiedChangeIds.Take(25));
    priorResources.Select(resource => resource.CloudResourceId).Should().BeEquivalentTo(cloudResourceIds.Select(id => (Guid?)id));
    priorProperties.Select(property => property.ResourceRowId).Should().BeEquivalentTo(resources.Select(resource => resource.ResourceRowId));

    IReadOnlyList<AzureInventoryResourceRecord> routingResources =
      await snapshots.ListResourcesByCloudResourceIdsAsync(scope, priorId, cloudResourceIds);
    IReadOnlyList<AzureInventoryTagReadModel> routingTags =
      await snapshots.ListTagsByResourceRowIdsAsync(scope, priorId, resources.Select(resource => resource.ResourceRowId).ToArray());

    routingResources.Select(resource => resource.CloudResourceId).Should().BeEquivalentTo(cloudResourceIds.Select(id => (Guid?)id));
    routingTags.Select(tag => tag.ResourceRowId).Should().BeEquivalentTo(resources.Select(resource => resource.ResourceRowId));

    async Task<Guid> InsertSnapshotAsync()
    {
      Guid packageId = Guid.NewGuid();
      await packages.InsertAsync(new AzureExtractorPackageRecord
      {
        PackageId = packageId,
        TenantId = scope.TenantId,
        WorkspaceId = scope.WorkspaceId,
        ProjectId = scope.ProjectId,
        CreatedUtc = utcNow,
        SchemaVersion = 1,
        OriginalFileName = "drift-inventory.zip",
        ManifestJson = "{}",
        PackageBytes = [0x50, 0x4B],
      });

      Guid snapshotId = Guid.NewGuid();
      await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
      {
        SnapshotId = snapshotId,
        TenantId = scope.TenantId,
        WorkspaceId = scope.WorkspaceId,
        ProjectId = scope.ProjectId,
        PackageId = packageId,
        CaptureStatus = AzureInventoryCaptureStatus.Pending,
        CreatedUtc = utcNow,
        UpdatedUtc = utcNow,
      });
      return snapshotId;
    }
  }

  [SkippableFact]
  public async Task CloudResourceIdentity_same_arm_id_across_snapshots_reuses_guid()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlCloudResourceIdentityDirectory directory = new(factory);
    ScopeContext scope = new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectA };

    Guid snapshotA = Guid.NewGuid();
    Guid snapshotB = Guid.NewGuid();
    const string armId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

    CloudResourceIdentityRecord first =
      await directory.UpsertOnSnapshotAsync(
        scope,
        CloudProvider.Azure,
        armId,
        snapshotA,
        "Microsoft.Storage/storageAccounts",
        "sub",
        "rg",
        "eastus",
        "sa1",
        CancellationToken.None);

    CloudResourceIdentityRecord second =
      await directory.UpsertOnSnapshotAsync(
        scope,
        CloudProvider.Azure,
        armId + "/",
        snapshotB,
        "Microsoft.Storage/storageAccounts",
        "sub",
        "rg",
        "eastus",
        "sa1",
        CancellationToken.None);

    second.CloudResourceId.Should().Be(first.CloudResourceId);
    second.LastSeenSnapshotId.Should().Be(snapshotB);
  }

  [SkippableFact]
  public async Task CloudResourceExplorer_work_counts_and_queues_exclude_other_workspaces_and_projects()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlCloudResourceIdentityDirectory directory = new(factory);
    SqlAzureExtractorPackageRepository packages = new(factory);
    SqlAzureInventorySnapshotRepository snapshots = new(factory);
    SqlAzureInventoryDiffRepository diffs = new(factory);
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
    ScopeContext foreignWorkspace = new() { TenantId = scope.TenantId, WorkspaceId = Guid.NewGuid(), ProjectId = scope.ProjectId };
    ScopeContext foreignProject = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() };
    DateTime now = DateTime.UtcNow;
    string armId = $"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/{Guid.NewGuid():N}";
    CloudResourceIdentityRecord identity = await directory.UpsertOnSnapshotAsync(
      scope, CloudProvider.Azure, armId, Guid.NewGuid(), "Microsoft.Storage/storageAccounts",
      "sub", "rg", "eastus", "shared-resource", CancellationToken.None);
    Guid resourceId = identity.CloudResourceId;
    Guid patternId = Guid.NewGuid();
    Guid versionId = Guid.NewGuid();
    string patternKey = $"test.explorer.{patternId:N}";

    await using SqlConnection connection = new(fixture.ConnectionString);
    await connection.OpenAsync();
    await connection.ExecuteAsync(
      """
      INSERT INTO dbo.RemediationPatterns
        (PatternId, TenantId, PatternKey, DisplayName, CreatedByActorKey, CreatedUtc, UpdatedUtc)
      VALUES (@PatternId, @TenantId, @PatternKey, N'Explorer test', N'author', @Now, @Now);
      INSERT INTO dbo.RemediationPatternVersions
        (VersionId, PatternId, TenantId, Version, Status, ControlObjective, ContentJson,
         AutomationLevel, AuthorActorKey, ApprovedByActorKey, ApprovedUtc, CreatedUtc, UpdatedUtc)
      VALUES (@VersionId, @PatternId, @TenantId, N'1.0.0', @ApprovedStatus, N'Fixture', N'{}',
              0, N'author', N'approver', @Now, @Now, @Now);
      """,
      new { patternId, versionId, scope.TenantId, patternKey, now,
        ApprovedStatus = (int)RemediationPatternStatus.Approved });

    // Identity deduplication is tenant-wide; the same resource can have work
    // items in independently scoped projects/workspaces.
    await AddWorkAsync(foreignWorkspace);
    await AddWorkAsync(foreignProject);
    await AssertVisibleWorkAsync(0);

    await AddWorkAsync(scope);
    await AssertVisibleWorkAsync(1);

    async Task AssertVisibleWorkAsync(int expected)
    {
      var (all, total) = await directory.ListForExplorerAsync(
        scope, null, null, null, CloudResourceExplorerWorkQueue.All, 1, 10);
      total.Should().Be(1);
      CloudResourceExplorerListItem item = all.Should().ContainSingle().Which;
      item.Identity.CloudResourceId.Should().Be(resourceId);
      item.WorkCounts.OpenOperationalFindingsCount.Should().Be(expected);
      item.WorkCounts.OpenRemediationInstancesCount.Should().Be(expected);
      item.WorkCounts.InventoryDriftChangeCount.Should().Be(expected);

      foreach (CloudResourceExplorerWorkQueue queue in new[]
        {
          CloudResourceExplorerWorkQueue.OpenFindings,
          CloudResourceExplorerWorkQueue.OpenRemediation,
          CloudResourceExplorerWorkQueue.RecentDrift,
        })
      {
        var (rows, count) = await directory.ListForExplorerAsync(scope, null, null, null, queue, 1, 10);
        count.Should().Be(expected);
        rows.Should().HaveCount(expected);
        if (expected != 0)
          rows.Single().Identity.CloudResourceId.Should().Be(resourceId);
      }
    }

    async Task AddWorkAsync(ScopeContext owner)
    {
      Guid findingId = Guid.NewGuid();
      await connection.ExecuteAsync(
        """
        INSERT INTO dbo.OperationalSecurityFindings
          (FindingId, TenantId, WorkspaceId, ProjectId, Provider, SourceSystem, SourceFindingId,
           CloudResourceId, Title, FirstObservedUtc, LastObservedUtc, Status, PayloadHashSha256,
           CreatedUtc, UpdatedUtc)
        VALUES (@FindingId, @TenantId, @WorkspaceId, @ProjectId, @Provider, N'explorer-test',
                @SourceFindingId, @ResourceId, N'Fixture', @Now, @Now, @OpenStatus, @Hash, @Now, @Now);
        INSERT INTO dbo.RemediationInstances
          (InstanceId, TenantId, WorkspaceId, ProjectId, FindingId, PatternId, PatternVersionId,
           PatternKey, FrozenPatternVersion, AutomationLevel, Status, CloudResourceId,
           CreatedByActorKey, CreatedUtc, UpdatedUtc)
        VALUES (NEWID(), @TenantId, @WorkspaceId, @ProjectId, @FindingId, @PatternId, @VersionId,
                @PatternKey, N'1.0.0', 0, @ClassifiedStatus, @ResourceId, N'creator', @Now, @Now);
        """,
        new
        {
          findingId, owner.TenantId, owner.WorkspaceId, owner.ProjectId,
          Provider = (int)CloudProvider.Azure, SourceFindingId = findingId.ToString("N"),
          resourceId, now, OpenStatus = (int)OperationalSecurityFindingStatus.Open,
          Hash = new byte[32], patternId, versionId, patternKey,
          ClassifiedStatus = (int)RemediationInstanceStatus.Classified,
        });

      Guid snapshotA = await InsertSnapshotAsync(owner);
      Guid snapshotB = await InsertSnapshotAsync(owner);
      Guid diffId = Guid.NewGuid();
      await diffs.InsertDiffAsync(owner, new AzureInventoryDiffPersistRequest
      {
        DiffId = diffId,
        SnapshotAId = snapshotA,
        SnapshotBId = snapshotB,
        Summary = new AzureInventoryDiffSummaryRecord
        {
          DiffId = diffId, SnapshotAId = snapshotA, SnapshotBId = snapshotB, TotalChanges = 1,
        },
        Changes =
        [
          new AzureInventoryChangeRecord
          {
            ChangeId = Guid.NewGuid(), SnapshotAId = snapshotA, SnapshotBId = snapshotB,
            CloudResourceId = resourceId, AzureResourceId = armId,
            ChangeType = AzureInventoryChangeType.ResourceModified,
          },
        ],
      });
    }

    async Task<Guid> InsertSnapshotAsync(ScopeContext owner)
    {
      Guid packageId = Guid.NewGuid();
      await packages.InsertAsync(new AzureExtractorPackageRecord
      {
        PackageId = packageId, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId,
        ProjectId = owner.ProjectId, CreatedUtc = now, SchemaVersion = 1,
        OriginalFileName = "explorer-scope.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4B],
      });
      Guid snapshotId = Guid.NewGuid();
      await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
      {
        SnapshotId = snapshotId, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId,
        ProjectId = owner.ProjectId, PackageId = packageId, CaptureStatus = AzureInventoryCaptureStatus.Pending,
        CreatedUtc = now, UpdatedUtc = now,
      });
      return snapshotId;
    }
  }

  [SkippableFact]
  public async Task CloudResourceExplorer_and_hub_identity_use_only_project_observations_and_mappings()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
    SqlConnectionFactory factory = new(fixture.ConnectionString);
    SqlCloudResourceIdentityDirectory directory = new(factory);
    SqlAzureExtractorPackageRepository packages = new(factory);
    SqlAzureInventorySnapshotRepository snapshots = new(factory);
    SqlAdvisoryTerraformRepresentationRepository mappings = new(factory);
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
    ScopeContext otherWorkspace = new() { TenantId = scope.TenantId, WorkspaceId = Guid.NewGuid(), ProjectId = scope.ProjectId };
    ScopeContext otherProject = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() };
    DateTime first = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    DateTime lastLocal = first.AddHours(1);
    const string resourceType = "Microsoft.Storage/storageAccounts";
    const string foreignType = "Microsoft.Compute/virtualMachines";
    const string foreignGroup = "foreign-resource-group";
    const string foreignName = "foreign-only-label";
    string armName = $"scoped-storage-{Guid.NewGuid():N}";
    string armId = $"/subscriptions/sub/resourceGroups/rg/providers/{resourceType}/{armName}";

    var initial = await AddObservationAsync(scope, first, resourceType, "old-local-group", "westus", "local-import");
    var local = await AddObservationAsync(scope, lastLocal, resourceType, "local-group", "eastus", "local-import");
    var foreignWorkspace = await AddObservationAsync(
      otherWorkspace, first.AddHours(2), foreignType, foreignGroup, "centralus", foreignName);
    var foreignProject = await AddObservationAsync(
      otherProject, first.AddHours(3), foreignType, foreignGroup, "southcentralus", foreignName);

    local.Resource.Should().Be(initial.Resource);
    foreignWorkspace.Resource.Should().Be(initial.Resource);
    foreignProject.Resource.Should().Be(initial.Resource);
    var global = await directory.TryGetByCloudResourceIdAsync(scope, initial.Resource);
    global!.LastSeenSnapshotId.Should().Be(foreignProject.Snapshot);
    global.ResourceType.Should().Be(foreignType);
    global.DisplayName.Should().Be(foreignName);
    var scoped = await directory.TryGetByCloudResourceIdInScopeAsync(scope, initial.Resource);
    scoped!.LastSeenSnapshotId.Should().Be(local.Snapshot);
    scoped.LastSeenUtc.Should().Be(lastLocal);
    AssertScopedMetadata(scoped);

    var (visible, total) = await directory.ListForExplorerAsync(
      scope, armName, resourceType, "local-group", CloudResourceExplorerWorkQueue.All, 1, 10);
    total.Should().Be(1);
    CloudResourceIdentityRecord explorer = visible.Should().ContainSingle().Which.Identity;
    explorer.LastSeenSnapshotId.Should().Be(local.Snapshot);
    explorer.LastSeenUtc.Should().Be(lastLocal);
    AssertScopedMetadata(explorer);

    await AssertNoMatchAsync(namePrefix: foreignName);
    await AssertNoMatchAsync(type: foreignType);
    await AssertNoMatchAsync(group: foreignGroup);

    (await mappings.TryGetMappingByCloudResourceIdAsync(scope, local.Snapshot, initial.Resource))
      .Should().NotBeNull();
    (await mappings.TryGetMappingByCloudResourceIdAsync(scope, foreignWorkspace.Snapshot, initial.Resource))
      .Should().BeNull();
    (await mappings.TryGetMappingByCloudResourceIdAsync(scope, foreignProject.Snapshot, initial.Resource))
      .Should().BeNull();

    void AssertScopedMetadata(CloudResourceIdentityRecord row)
    {
      row.CloudResourceId.Should().Be(initial.Resource);
      row.DisplayName.Should().Be(armName);
      row.ResourceType.Should().Be(resourceType);
      row.ResourceGroupOrProject.Should().Be("local-group");
      row.Region.Should().Be("eastus");
      row.SubscriptionOrAccountId.Should().Be("sub");
    }

    async Task AssertNoMatchAsync(string? namePrefix = null, string? type = null, string? group = null)
    {
      var (rows, count) = await directory.ListForExplorerAsync(
        scope, namePrefix, type, group, CloudResourceExplorerWorkQueue.All, 1, 10);
      rows.Should().BeEmpty();
      count.Should().Be(0);
    }

    async Task<(Guid Snapshot, Guid Resource)> AddObservationAsync(
      ScopeContext owner, DateTime observedUtc, string type, string group, string region, string importedName)
    {
      Guid packageId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
      await packages.InsertAsync(new AzureExtractorPackageRecord
      {
        PackageId = packageId, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId,
        CreatedUtc = observedUtc, SchemaVersion = 1, OriginalFileName = "explorer-observation.zip",
        ManifestJson = "{}", PackageBytes = [0x50, 0x4B],
      });
      await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
      {
        SnapshotId = snapshotId, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId,
        PackageId = packageId, CaptureStatus = AzureInventoryCaptureStatus.Pending,
        CapturedUtc = observedUtc, CreatedUtc = observedUtc, UpdatedUtc = observedUtc,
      });
      var identity = await directory.UpsertOnSnapshotAsync(owner, CloudProvider.Azure, armId, snapshotId,
        type, "sub", group, region, importedName);
      await snapshots.MaterializeSnapshotAsync(owner, snapshotId, new AzureInventorySnapshotMaterializeWriteRequest
      {
        CaptureStatus = AzureInventoryCaptureStatus.Succeeded, ResourceCount = 1,
        Resources =
        [
          new AzureInventoryResourceRecord
          {
            ResourceRowId = Guid.NewGuid(), SnapshotId = snapshotId, TenantId = owner.TenantId,
            CloudResourceId = identity.CloudResourceId, AzureResourceId = armId, ResourceType = type,
            ResourceGroup = group, Region = region, SubscriptionId = "sub",
          },
        ],
      });
      await mappings.ReplaceMappingsAsync(owner, snapshotId,
      [
        new AdvisoryTerraformResourceMappingRecord
        {
          MappingId = Guid.NewGuid(),
          SnapshotId = snapshotId, CloudResourceId = identity.CloudResourceId, AzureResourceId = armId,
          TerraformAddress = "azurerm_storage_account.shared", CategoryFolder = "storage",
          GenerationMethod = AdvisoryTerraformGenerationMethod.SnapshotReconstruction,
        },
      ]);
      return (snapshotId, identity.CloudResourceId);
    }
  }

  [SkippableFact]
  public async Task CloudResourceExplorer_orders_same_timestamp_resources_across_pages()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
    SqlCloudResourceIdentityDirectory directory = new(new SqlConnectionFactory(fixture.ConnectionString));
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    List<CloudResourceIdentitySnapshotWrite> resources = Enumerable.Range(0, 4)
      .Select(index => new CloudResourceIdentitySnapshotWrite(
        $"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/paging{index}",
        "Microsoft.Storage/storageAccounts", "sub", "rg", "eastus", $"paging{index}")).ToList();
    IReadOnlyDictionary<string, CloudResourceIdentityRecord> batch =
      await directory.UpsertSnapshotBatchAsync(scope, CloudProvider.Azure, Guid.NewGuid(), resources);

    batch.Values.Select(resource => resource.LastSeenUtc).Distinct().Should().ContainSingle();
    Guid[] expectedIds = batch.Values
      .Select(resource => new SqlGuid(resource.CloudResourceId))
      .Order()
      .Select(id => id.Value)
      .ToArray();

    var (firstPage, totalCount) = await directory.ListForExplorerAsync(
      scope, null, null, null, CloudResourceExplorerWorkQueue.All, page: 1, pageSize: 2);
    var (secondPage, _) = await directory.ListForExplorerAsync(
      scope, null, null, null, CloudResourceExplorerWorkQueue.All, page: 2, pageSize: 2);

    totalCount.Should().Be(4);
    firstPage.Select(row => row.Identity.CloudResourceId).Should().Equal(expectedIds[..2]);
    secondPage.Select(row => row.Identity.CloudResourceId).Should().Equal(expectedIds[2..]);
  }

  [SkippableFact]
  public async Task Identity_batch_persists_ai_workload_kind_for_classified_resource_types()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
    SqlCloudResourceIdentityDirectory directory = new(new SqlConnectionFactory(fixture.ConnectionString));
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    const string armId =
      "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/fnd185-kind";
    CloudResourceIdentitySnapshotWrite write = new(
      armId,
      "Microsoft.CognitiveServices/accounts",
      "sub",
      "rg",
      "eastus",
      "fnd185-kind",
      AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
    IReadOnlyDictionary<string, CloudResourceIdentityRecord> batch =
      await directory.UpsertSnapshotBatchAsync(scope, CloudProvider.Azure, Guid.NewGuid(), [write]);
    batch.Values.Single().AiWorkloadKind.Should().Be(AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
  }

  [SkippableFact]
  public async Task Identity_batch_crosses_buffer_boundary_reuses_ids_and_preserves_null_metadata_and_tenant_isolation()
  {
    Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
    SqlCloudResourceIdentityDirectory directory = new(new SqlConnectionFactory(fixture.ConnectionString));
    ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    Guid snapshotA = Guid.NewGuid();
    Guid snapshotB = Guid.NewGuid();
    List<CloudResourceIdentitySnapshotWrite> rows = Enumerable.Range(0, 1001)
      .Select(index => new CloudResourceIdentitySnapshotWrite(
        $"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/batch{index}",
        "Microsoft.Storage/storageAccounts", "sub", "rg", "eastus", $"batch{index}")).ToList();
    IReadOnlyDictionary<string, CloudResourceIdentityRecord> first =
      await directory.UpsertSnapshotBatchAsync(scope, CloudProvider.Azure, snapshotA, rows);
    first.Should().HaveCount(rows.Count);
    CloudResourceIdentitySnapshotWrite updated = rows[0] with { ExternalResourceId = rows[0].ExternalResourceId + "/", Region = "westus" };
    IReadOnlyDictionary<string, CloudResourceIdentityRecord> second = await directory.UpsertSnapshotBatchAsync(
      scope, CloudProvider.Azure, snapshotB,
      [updated, updated with { ResourceType = null, SubscriptionOrAccountId = null, Region = null, DisplayName = null }]);
    CloudResourceIdentityRecord identity = second.Values.Single();
    CloudResourceIdentityRecord original = first[identity.ExternalResourceIdNormalized];
    identity.CloudResourceId.Should().Be(original.CloudResourceId);
    identity.FirstSeenSnapshotId.Should().Be(snapshotA);
    identity.FirstSeenUtc.Should().Be(original.FirstSeenUtc);
    identity.LastSeenSnapshotId.Should().Be(snapshotB);
    identity.Region.Should().Be("westus");
    identity.DisplayName.Should().Be(rows[0].DisplayName);
    identity.ResourceType.Should().Be(rows[0].ResourceType);

    ScopeContext otherTenant = new() { TenantId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectA };
    IReadOnlyDictionary<string, CloudResourceIdentityRecord> isolated = await directory.UpsertSnapshotBatchAsync(
      otherTenant, CloudProvider.Azure, snapshotB, [rows[0]]);
    isolated.Values.Single().CloudResourceId.Should().NotBe(identity.CloudResourceId);
    (await directory.UpsertSnapshotBatchAsync(scope, CloudProvider.Azure, snapshotB, [])).Should().BeEmpty();
  }
}
