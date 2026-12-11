using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.ArchitectureIntelligence.ScopedEvidenceAssertions;
using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ScopedEvidenceAssertionTests
{
    private static DateTimeOffset Start => new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static Guid ResourceId => Guid.Parse("10000000-0000-4000-8000-000000000001");
    private static Guid SnapshotId => Guid.Parse("10000000-0000-4000-8000-000000000002");
    private static ProjectScopeKey Scope => ProjectScopeKey.Create(
        Guid.Parse("10000000-0000-4000-8000-000000000003"), Guid.Parse("10000000-0000-4000-8000-000000000004"),
        Guid.Parse("10000000-0000-4000-8000-000000000005"));
    private static ResourceAnalysisCoverage.Binding Pin =>
        new(ProjectSnapshotScopeKey.Create(Scope, SnapshotId), new string('a', 64));

    private readonly IEvidenceValidationPipeline pipeline = new EvidenceValidationPipeline();

    [Fact]
    public void Conflicting_sources_keep_originals_exact_overlap_and_dependencies()
    {
        string[] lineage = ["snapshot-a"];
        var a = Input("a", "True") with { Lineage = lineage };
        var b = Input("b", "false") with
        {
            Claim = a.Claim with { Property = "properties.allowBlobPublicAccess" },
            OriginalResourceId = "independently-resolved-arm-alias",
            ApplicableFrom = Start.AddHours(1),
            ApplicableUntil = Start.AddHours(3),
        };

        var report = pipeline.DetectContradictions(Pin, [b, a]);
        lineage[0] = "caller-mutation";

        Assert.Equal(Status.Conflict, report.Status);
        var conflict = Assert.Single(report.Conflicts);
        Assert.Equal(Start.AddHours(1), conflict.OverlapFrom);
        Assert.Equal(Start.AddHours(2), conflict.OverlapUntil);
        Assert.Equal(["a", "b", "snapshot-a"], conflict.Dependencies);
        Assert.Equal("true", Assert.Single(conflict.First.Observations).Canonical!.Value);
        Assert.Equal("false", Assert.Single(conflict.Second.Observations).Canonical!.Value);
        Assert.Equal("True", Assert.Single(conflict.First.Observations).Original.Value.Text);
        Assert.Equal("independently-resolved-arm-alias", Assert.Single(conflict.Second.Observations).Original.OriginalResourceId);
        Assert.Equal("properties.allowBlobPublicAccess", Assert.Single(conflict.Second.Observations).Original.Claim.Property);
    }

    [Fact]
    public void Duplicate_aliases_group_without_losing_source_receipts_or_creating_extra_conflicts()
    {
        var a = Input("a", "enabled");
        var b = Input("b", "true") with { Claim = a.Claim with { Property = "tf.allow_nested_items_to_be_public" } };
        var c = Input("c", "disabled");

        var report = pipeline.DetectContradictions(Pin, [a, b, c]);
        var conflict = Assert.Single(report.Conflicts);

        Assert.Equal(["a", "b", "c"], conflict.Dependencies);
        Assert.Equal(2, Math.Max(conflict.First.Observations.Count, conflict.Second.Observations.Count));
        Assert.All(report.Observations, row => Assert.Equal("AllowBlobPublicAccess", row.Canonical!.Claim.Property));
        Assert.Equal(Status.NoConflictObserved, pipeline.DetectContradictions(Pin, [a, b]).Status);
        Assert.Equal(Status.Incomparable, pipeline.DetectContradictions(Pin, [a, a]).Status);
    }

    [Theory]
    [InlineData("different-property")]
    [InlineData("different-state")]
    [InlineData("different-plane")]
    [InlineData("touching-intervals")]
    [InlineData("different-resource")]
    public void Differences_in_context_do_not_produce_contradictions(string difference)
    {
        var a = Input("a", "true");
        var b = Input("b", "false");

        b = difference switch
        {
            "different-property" => b with { Claim = b.Claim with { Property = "publicNetworkAccess" } },
            "different-state" => b with { Claim = b.Claim with { State = AssertionState.Desired } },
            "different-plane" => b with { Claim = b.Claim with { Plane = EvidencePlane.DataPlane } },
            "touching-intervals" => b with { ApplicableFrom = Start.AddHours(2), ApplicableUntil = Start.AddHours(3) },
            "different-resource" => b with { CloudResourceId = Guid.NewGuid() },
            _ => throw new ArgumentOutOfRangeException(nameof(difference)),
        };

        var report = pipeline.DetectContradictions(Pin, [a, b]);
        Assert.Equal(Status.Incomparable, report.Status);
        Assert.Empty(report.Conflicts);
        Assert.All(report.Observations, row => Assert.NotNull(row.Canonical));
    }

    [Fact]
    public void Defender_copies_share_one_measurement_and_keep_both_receipts()
    {
        MeasurementOrigin origin = new("defender-for-cloud", "assessment-42");
        var graph = Input("graph-receipt", "True") with { Source = "resource-graph", Origin = origin };
        var exported = Input("export-receipt", "enabled") with
        {
            Source = "continuous-export",
            Origin = origin with { Producer = "DEFENDER-FOR-CLOUD" },
            Claim = graph.Claim with { Property = "properties.allowBlobPublicAccess" },
        };
        var separate = Input("direct-probe-receipt", "true") with
        {
            Source = "direct-arm-probe",
            Origin = new("direct-arm-probe", "read-57"),
        };

        var copies = Assert.Single(pipeline.DetectContradictions(Pin, [graph, exported]).ComparableGroups);
        Assert.Equal(1, copies.KnownMeasurementCount);
        Assert.False(copies.IndependentlyCorroborated);
        Assert.Equal(["graph-receipt", "export-receipt"], copies.Observations.Select(row => row.Original.EvidenceReference));

        var confirmed = Assert.Single(pipeline.DetectContradictions(Pin, [graph, exported, separate]).ComparableGroups);
        Assert.Equal(2, confirmed.KnownMeasurementCount);
        Assert.True(confirmed.IndependentlyCorroborated);
    }

    [Theory]
    [InlineData("unknown-origin", 1)]
    [InlineData("shared-lineage", 2)]
    [InlineData("same-producer", 2)]
    [InlineData("competing-origin-on-one-receipt", 0)]
    [InlineData("unverified", 1)]
    public void Receipt_count_and_agreement_cannot_establish_independence(string scenario, int expectedKnown)
    {
        var a = Input("assessment-receipt", "true") with
        {
            Origin = new("defender-for-cloud", "assessment-42"),
            Lineage = ["producer-root-42"],
        };
        var b = Input("second-receipt", "true") with { Origin = new("different-producer", "read-57") };
        b = scenario switch
        {
            "unknown-origin" => b with { Origin = null },
            "shared-lineage" => b with { Lineage = ["producer-root-42"] },
            "same-producer" => b with { Origin = new("defender-for-cloud", "assessment-43") },
            "competing-origin-on-one-receipt" => b with { EvidenceReference = a.EvidenceReference },
            "unverified" => b with { ProvenanceVerified = false },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };

        var report = pipeline.DetectContradictions(Pin, [a, b]);
        var group = Assert.Single(report.ComparableGroups);
        Assert.Equal(2, report.Observations.Count);
        Assert.Equal(expectedKnown, group.KnownMeasurementCount);
        Assert.False(group.IndependentlyCorroborated);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("unknown")]
    [InlineData("partial")]
    [InlineData("permission")]
    [InlineData("provenance")]
    [InlineData("invalid-time")]
    public void Missing_or_unverified_values_cannot_negate_explicit_observations(string unavailable)
    {
        var good = Input("good", "true");
        var other = Input("other", "false");
        other = unavailable switch
        {
            "missing" => other with { Value = new(ValueKind.Boolean, null) },
            "unknown" => other with { Value = new(ValueKind.Unknown, "unknown") },
            "partial" => other with { Completeness = AnalyticalCapability.EvidenceStatus.Missing },
            "permission" => other with { CollectionPermissionVerified = false },
            "provenance" => other with { Provenance = ProvenanceKind.AiInference },
            "invalid-time" => other with { ApplicableUntil = Start },
            _ => throw new ArgumentOutOfRangeException(nameof(unavailable)),
        };

        var report = pipeline.DetectContradictions(Pin, [good, other]);
        Assert.Equal(Status.Incomplete, report.Status);
        Assert.Empty(report.Conflicts);
        var retained = Assert.Single(report.Observations, row => row.Original.EvidenceReference == "other");
        Assert.Equal(other.Value, retained.Original.Value);
        Assert.Null(retained.Canonical);
    }

    [Fact]
    public void Compatible_duration_units_compare_exactly_and_absent_units_do_not_default()
    {
        var a = Input("a", "true");
        var claim = a.Claim with { ResourceType = "Microsoft.Storage/storageAccounts/blobServices",
            Property = "properties.deleteRetentionPolicy.days" };
        a = a with { Claim = claim, Value = new(ValueKind.Duration, "1.5", "d") };
        var b = Input("b", "false") with { Claim = claim, Value = new(ValueKind.Duration, "36", "h") };
        var report = pipeline.DetectContradictions(Pin, [a, b]);

        Assert.Equal(Status.NoConflictObserved, report.Status);
        Assert.All(report.Observations, row => Assert.Equal("129600", row.Canonical!.Value));
        Assert.Equal(Status.Conflict, pipeline.DetectContradictions(Pin,
            [a, b with { Value = new(ValueKind.Duration, "30", "h") }]).Status);
        Assert.Equal(Status.Incomplete, pipeline.DetectContradictions(Pin,
            [a, b with { Value = new(ValueKind.Duration, "36") }]).Status);
    }

    [Fact]
    public void Pairwise_time_comparison_does_not_join_nonoverlapping_assertions_transitively()
    {
        var a = Input("a", "true");
        var b = Input("b", "true") with { ApplicableFrom = Start.AddHours(1), ApplicableUntil = Start.AddHours(4) };
        var c = Input("c", "false") with { ApplicableFrom = Start.AddHours(2), ApplicableUntil = Start.AddHours(3) };

        var conflict = Assert.Single(pipeline.DetectContradictions(Pin, [a, b, c]).Conflicts);

        Assert.Equal(["b", "c"], conflict.Dependencies);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("snapshot")]
    [InlineData("digest")]
    public void Foreign_scope_is_neither_compared_nor_returned(string difference)
    {
        Guid other = Guid.NewGuid();
        var project = ProjectScopeKey.Create(
            difference == "tenant" ? other : Scope.TenantId,
            difference == "workspace" ? other : Scope.WorkspaceId,
            difference == "project" ? other : Scope.ProjectId);
        var pin = new ResourceAnalysisCoverage.Binding(
            ProjectSnapshotScopeKey.Create(project, difference == "snapshot" ? other : SnapshotId),
            difference == "digest" ? new string('b', 64) : Pin.EvidenceFingerprint);

        var report = pipeline.DetectContradictions(Pin, [Input("local", "true"), Input("private", "false") with { Binding = pin }]);

        Assert.Equal(Status.Incomparable, report.Status);
        Assert.Equal("local", Assert.Single(report.Observations).Original.EvidenceReference);
        Assert.Empty(report.Conflicts);
    }

    [Fact]
    public void One_receipt_with_conflicting_content_is_quarantined_without_overwriting_either_original()
    {
        var report = pipeline.DetectContradictions(Pin, [Input("same", "true"), Input("same", "false")]);

        Assert.Equal(Status.Incomplete, report.Status);
        Assert.Empty(report.Conflicts);
        Assert.Equal(2, report.Observations.Count);
        Assert.All(report.Observations, row => Assert.Equal(Qualification.AmbiguousReceipt, row.Qualification));
    }

    [Fact]
    public void Public_network_perimeter_is_not_a_synonym_for_disabled()
    {
        var a = Input("rest", "true");
        var network = a.Claim with { Property = "properties.publicNetworkAccess" };
        a = a with { Claim = network, Value = new(ValueKind.NetworkAccess, "SecuredByPerimeter") };
        var b = Input("another-source", "false") with { Claim = network with { Property = "tf.public_network_access_enabled" } };
        var unsupported = Input("other-provider", "false") with { Claim = network with { Provider = CloudProvider.Aws } };

        var report = pipeline.DetectContradictions(Pin, [unsupported, b, a]);

        Assert.Equal(Status.Conflict, report.Status);
        Assert.Equal(["another-source", "rest"], Assert.Single(report.Conflicts).Dependencies);
        Assert.Equal(Qualification.UnsupportedProperty, report.Observations[0].Qualification);
        Assert.Contains(report.Observations, row => row.Canonical?.Value == "secured-by-perimeter");
    }

    [Fact]
    public void Oversize_input_and_cancellation_produce_no_determination()
    {
        var input = Input("a", "true");

        Assert.Equal(Status.InvalidBatch, pipeline.DetectContradictions(Pin, Enumerable.Repeat(input, 257).ToArray()).Status);
        Assert.Throws<OperationCanceledException>(() => pipeline.DetectContradictions(Pin, [input], new CancellationToken(true)));
    }

    private static Assertion Input(string reference, string value) =>
        new(Pin, ResourceId, "original-resource-alias", new(CloudProvider.Azure, "Microsoft.Storage/storageAccounts",
            "allowBlobPublicAccess", AssertionState.Observed, EvidencePlane.ControlPlane),
            "verified-arm-source", new("azure-inventory", 1), ProvenanceKind.ObservedFact, reference, [],
            new(ValueKind.Boolean, value), true, true, AnalyticalCapability.EvidenceStatus.Complete,
            Start, Start, Start.AddHours(2));
}
