using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Manifest;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Manifest;

using FluentAssertions;

using Cm = ArchLucid.Contracts.Manifest;
using DmSec = ArchLucid.Core.Manifest.Sections;

namespace ArchLucid.Decisioning.Tests;
[Trait("Category", "Unit")]

public sealed class AuthorityCommitProjectionBuilderTests
{
    [Fact]
    public async Task Build_projects_topology_services_datastores_and_relationships()
    {
        IAuthorityCommitProjectionBuilder sut = new AuthorityCommitProjectionBuilder();
        ManifestDocument model = new()
        {
            RunId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            FindingsSnapshotId = Guid.NewGuid(),
            DecisionTraceId = Guid.NewGuid(),
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            ManifestHash = "x",
            RuleSetId = "r",
            RuleSetVersion = "1",
            RuleSetHash = "h",
            Metadata = { Version = "v1", Summary = "S", Name = "N" }
        };
        model.Topology.Services.Add(
            new Cm.ManifestService
            {
                ServiceId = "a",
                ServiceName = "Api",
                ServiceType = ServiceType.Api,
                RuntimePlatform = RuntimePlatform.AppService,
            });
        model.Topology.Relationships.Add(
            new Cm.ManifestRelationship
            {
                SourceId = "a",
                TargetId = "b",
                RelationshipType = RelationshipType.ReadsFrom
            });

        Cm.GoldenManifest c = await sut.BuildAsync(
            model,
            new()
            {
                SystemName = "Contoso"
            },
            CancellationToken.None);
        c.Services.Should().HaveCount(1);
        c.Datastores.Should().BeEmpty();
        c.Relationships.Should().HaveCount(1, "ADR 0030 PR A3 — TopologySection.Relationships now round-trips through the authority FK chain");
        c.Relationships[0].SourceId.Should().Be("a");
        c.Relationships[0].TargetId.Should().Be("b");
        c.RunId.Should().Be(model.RunId.ToString("N"), "ADR 0030 PR A3 — RunId projects as no-dashes (N) for API path consistency");
        c.SystemName.Should().Be("Contoso");
    }

    [Fact]
    public async Task Build_preserves_typed_datastore_and_linked_relationship()
    {
        IAuthorityCommitProjectionBuilder sut = new AuthorityCommitProjectionBuilder();
        ManifestDocument model = new()
        {
            Metadata = { Version = "v1" },
        };
        model.Topology.Services.Add(new Cm.ManifestService
        {
            ServiceId = "orders-api",
            ServiceName = "Orders API",
            ServiceType = ServiceType.Api,
            RuntimePlatform = RuntimePlatform.AppService,
        });
        model.Topology.Datastores.Add(new Cm.ManifestDatastore
        {
            DatastoreId = "orders-db",
            DatastoreName = "Orders database",
            DatastoreType = DatastoreType.Sql,
            RuntimePlatform = RuntimePlatform.SqlServer,
        });
        model.Topology.Relationships.Add(new Cm.ManifestRelationship
        {
            SourceId = "orders-api",
            TargetId = "orders-db",
            RelationshipType = RelationshipType.ReadsFrom,
        });

        Cm.GoldenManifest projection = await sut.BuildAsync(
            model, new() { SystemName = "Orders" }, CancellationToken.None);

        Cm.ManifestDatastore datastore = projection.Datastores.Should().ContainSingle().Subject;
        datastore.DatastoreId.Should().Be("orders-db");
        datastore.DatastoreName.Should().Be("Orders database");
        datastore.DatastoreType.Should().Be(DatastoreType.Sql);
        datastore.RuntimePlatform.Should().Be(RuntimePlatform.SqlServer);
        Cm.ManifestRelationship relationship = projection.Relationships.Should().ContainSingle().Subject;
        relationship.SourceId.Should().Be("orders-api");
        relationship.TargetId.Should().Be(datastore.DatastoreId);
        relationship.RelationshipType.Should().Be(RelationshipType.ReadsFrom);
    }

    [Fact]
    public async Task Build_projects_diagram_semantics_from_manifest_and_request_actors()
    {
        IAuthorityCommitProjectionBuilder sut = new AuthorityCommitProjectionBuilder();
        ManifestDocument model = new()
        {
            RunId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            FindingsSnapshotId = Guid.NewGuid(),
            DecisionTraceId = Guid.NewGuid(),
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            ManifestHash = "x",
            RuleSetId = "r",
            RuleSetVersion = "1",
            RuleSetHash = "h",
            Metadata = { Version = "v1", Summary = "S", Name = "N" },
        };
        model.Constraints.MandatoryConstraints.Add("EU data residency");
        model.Requirements.Covered.Add(new DmSec.RequirementCoverageItem
        {
            RequirementName = "encryption-at-rest",
            RequirementText = "Encrypt data at rest",
            IsMandatory = true,
            CoverageStatus = "Covered",
        });
        model.Decisions.Add(new ResolvedArchitectureDecision
        {
            DecisionId = "dec-1",
            Title = "Use private endpoints",
            Category = "network",
            SelectedOption = "private-link",
            Rationale = "Prior review",
        });
        model.Security.Controls.Add(new DmSec.SecurityPostureItem
        {
            ControlName = "External trust boundary",
            Status = "stated",
            ControlId = "trust-1",
            Impact = string.Empty,
        });

        Cm.GoldenManifest c = await sut.BuildAsync(
            model,
            new()
            {
                SystemName = "Contoso",
                DraftActors =
                [
                    new ActorDescriptor
                    {
                        Label = "Partner user",
                        Kind = ActorKind.Human,
                        TrustOrigin = TrustOrigin.External,
                        Contract = InteractionContract.Sync,
                    },
                ],
            },
            CancellationToken.None);

        c.DiagramSemantics.Actors.Should().ContainSingle();
        c.DiagramSemantics.TrustBoundaryLabels.Should().Contain("Partner user (External)");
        c.DiagramSemantics.TrustBoundaryLabels.Should().Contain("External trust boundary");
        c.DiagramSemantics.RequirementLabels.Should().Contain("EU data residency");
        c.DiagramSemantics.RequirementLabels.Should().Contain("Encrypt data at rest");
        c.DiagramSemantics.DecisionLabels.Should().ContainSingle(label => label.Contains("Use private endpoints", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_governance_does_not_infer_low_risk_or_cost_when_no_stored_signals()
    {
        IAuthorityCommitProjectionBuilder sut = new AuthorityCommitProjectionBuilder();
        ManifestDocument model = new()
        {
            RunId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            FindingsSnapshotId = Guid.NewGuid(),
            DecisionTraceId = Guid.NewGuid(),
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            ManifestHash = "x",
            RuleSetId = "r",
            RuleSetVersion = "1",
            RuleSetHash = "h",
            Metadata = { Version = "v1", Summary = "S", Name = "N" },
        };

        Cm.GoldenManifest c = await sut.BuildAsync(
            model,
            new() { SystemName = "Contoso" },
            CancellationToken.None);

        c.Governance.RiskClassification.Should().BeEmpty();
        c.Governance.CostClassification.Should().BeEmpty();
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Decision_synopsis_replay_obeys_the_persisted_boundary_selector(bool corrected)
    {
        string prefix = new('x', 198);
        ResolvedArchitectureDecision decision = new() { Title = prefix + "𠀀 and more" };
        ManifestDocument manifest = new()
        {
            Decisions = [decision],
            Metadata = { Version = "v1", UseUnicodeDecisionSynopsis = corrected },
        };
        Assert.True(ManifestDecisionSynopsisFormatter.NeedsUnicodeBoundaryPin(decision));
        Assert.False(ManifestDecisionSynopsisFormatter.NeedsUnicodeBoundaryPin(new() { Title = new string('a', 250) }));

        string persisted = System.Text.Json.JsonSerializer.Serialize(manifest.Metadata);
        using (System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(persisted))
        {
            bool hasProperty = doc.RootElement.TryGetProperty(
                nameof(DmSec.ManifestMetadata.UseUnicodeDecisionSynopsis),
                out _);

            Assert.Equal(corrected, hasProperty);
        }
 
        Cm.GoldenManifest before = await new AuthorityCommitProjectionBuilder().BuildAsync(
            manifest, new() { SystemName = "Fixture" });
        manifest.Metadata = System.Text.Json.JsonSerializer.Deserialize<DmSec.ManifestMetadata>(persisted)!;
        Cm.GoldenManifest replay = await new AuthorityCommitProjectionBuilder().BuildAsync(
            manifest, new() { SystemName = "Fixture" });

        string expected = corrected ? prefix + "…" : prefix + "\uD840…";
        Assert.Equal(expected, Assert.Single(replay.DiagramSemantics.DecisionLabels));
        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(before),
            System.Text.Json.JsonSerializer.Serialize(replay));
    }

}
