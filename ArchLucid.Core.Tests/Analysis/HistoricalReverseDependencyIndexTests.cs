using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Core.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HistoricalReverseDependencyIndexTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(
        new("11111111-1111-4111-8111-111111111111"),
        new("22222222-2222-4222-8222-222222222222"),
        new("33333333-3333-4333-8333-333333333333"));
    private static readonly ProjectScopeKey Other = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId,
        new("44444444-4444-4444-8444-444444444444"));
    private static readonly string BadDigest = new('a', 64);
    private static readonly string GoodDigest = new('b', 64);

    [Fact]
    public void Shared_verified_dependencies_reach_findings_and_negative_conclusions()
    {
        var stage = Record("stage", [Pin("2", BadDigest.ToUpperInvariant())]);
        var finding = Record("finding", [], [new("stage", true)], RecordKind.Finding);
        var negative = Record("negative", [], [new("stage", true)], RecordKind.NegativeConclusion);
        var assessment = Record("assessment", [], [new("finding", true), new("negative", true)], RecordKind.Assessment);
        var results = Assess(assessment, negative, stage, finding);

        Assert.Equal(
            new[] { "assessment", "finding", "negative", "stage" },
            results.Select(impact => impact.RecordId).OrderBy(id => id, StringComparer.Ordinal));
        Assert.All(results, impact =>
        {
            Assert.Equal(ImpactState.ConfirmedExposure, impact.State);
            Assert.Equal("stage", impact.WitnessRecordId);
        });
        Assert.Contains(results, result => result.Kind == RecordKind.NegativeConclusion);
        Assert.Equal(results, Assess(stage, finding, negative, assessment));
    }

    [Fact]
    public void Only_verified_incompatible_versions_or_digests_can_exclude_a_pin()
    {
        var results = Assess(
            Record("older", [Pin("1", BadDigest)]),
            Record("other-build", [Pin("2", GoodDigest)]),
            Record("unverified-difference", [Pin("1", GoodDigest, false)]),
            Record("missing-build", [Pin("2", null)]),
            Record("missing-version", [Pin(null, BadDigest)]));

        Assert.Equal(ImpactState.DemonstrablyUnaffected, StateOf(results, "older"));
        Assert.Equal(ImpactState.DemonstrablyUnaffected, StateOf(results, "other-build"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(results, "unverified-difference"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(results, "missing-build"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(results, "missing-version"));
    }

    [Fact]
    public void Unverified_links_cannot_promote_transitive_exposure_to_confirmed()
    {
        var results = Assess(
            Record("source", [Pin("2", BadDigest)]),
            Record("uncertain", [], [new("source", true), new("source", false)]),
            Record("negative", [], [new("uncertain", true)], RecordKind.NegativeConclusion));

        Assert.Equal(ImpactState.ConfirmedExposure, StateOf(results, "source"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(results, "uncertain"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(results, "negative"));
    }

    [Fact]
    public void Missing_or_incomplete_lineage_widens_only_the_relevant_dependency_branch()
    {
        var results = Assess(
            Record("missing", [], [new("not-retained", true)]),
            Record("incomplete", [], complete: false),
            Record("consumer", [], [new("missing", true), new("incomplete", true)]),
            Record("unrelated", [new(ComponentKind.Policy, "different-policy", "2", BadDigest, true)]));

        Assert.Equal(ImpactState.UnknownLineage, StateOf(results, "missing"));
        Assert.Equal(ImpactState.UnknownLineage, StateOf(results, "incomplete"));
        Assert.Equal(ImpactState.UnknownLineage, StateOf(results, "consumer"));
        Assert.Equal(ImpactState.DemonstrablyUnaffected, StateOf(results, "unrelated"));
    }

    [Fact]
    public void Cycles_do_not_certify_unaffected_and_do_not_discard_exact_exposure()
    {
        var a = Record("cycle-a", [], [new("cycle-b", true)]);
        var b = Record("cycle-b", [], [new("cycle-a", true)]);
        var downstream = Record("downstream", [], [new("cycle-a", true)]);
        Assert.All(Assess(a, b, downstream), result => Assert.Equal(ImpactState.UnknownLineage, result.State));

        var confirmed = b with { Components = [Pin("2", BadDigest)] };
        var exposure = Assess(a, confirmed, downstream);
        Assert.Equal(ImpactState.ConfirmedExposure, StateOf(exposure, "cycle-b"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(exposure, "cycle-a"));
        Assert.Equal(ImpactState.PotentiallyAffected, StateOf(exposure, "downstream"));
    }

    [Fact]
    public void Scoped_index_has_no_cross_project_or_duplicate_record_path()
    {
        var item = Record("same-id", [Pin("2", BadDigest)]);
        Assert.Throws<ArgumentException>(() => new HistoricalReverseDependencyIndex(Scope, [item, item with { Scope = Other }]));
        Assert.Throws<ArgumentException>(() => new HistoricalReverseDependencyIndex(Scope, [item, item]));
        var index = new HistoricalReverseDependencyIndex(Scope, [item]);
        Assert.Throws<ArgumentException>(() => index.Assess(Other, Target()));
        var otherTenant = ProjectScopeKey.Create(Other.ProjectId, Scope.WorkspaceId, Scope.ProjectId);
        Assert.Throws<ArgumentException>(() => index.Assess(otherTenant, Target()));
    }

    [Fact]
    public void Verified_exact_version_without_digest_supports_a_version_only_defect()
    {
        var index = new HistoricalReverseDependencyIndex(Scope, [Record("stage", [Pin("2", null)])]);
        var result = Assert.Single(index.Assess(Scope, new(ComponentKind.Component, "shared-engine", ["2"], [])));
        Assert.Equal(ImpactState.ConfirmedExposure, result.State);
        Assert.Throws<ArgumentException>(() => index.Assess(Scope, new(ComponentKind.Component, "shared-engine", [], [])));
    }

    [Fact]
    public void Index_captures_an_immutable_witness_snapshot()
    {
        ComponentPin[] pins = [Pin("2", BadDigest)];
        var index = new HistoricalReverseDependencyIndex(Scope, [Record("stage", pins)]);
        pins[0] = Pin("1", GoodDigest);
        Assert.Equal(ImpactState.ConfirmedExposure, Assert.Single(index.Assess(Scope, Target())).State);
    }

    private static Defect Target() => new(ComponentKind.Component, "shared-engine", ["2"], [BadDigest]);

    private static ComponentPin Pin(string? version, string? sha, bool verified = true) =>
        new(ComponentKind.Component, "shared-engine", version, sha, verified);

    private static Entry Record(string id, IReadOnlyList<ComponentPin> pins, IReadOnlyList<InputLink>? inputs = null,
        RecordKind kind = RecordKind.StageOutput, bool complete = true) => new(Scope, id, kind, complete, pins, inputs ?? []);

    private static IReadOnlyList<Impact> Assess(params Entry[] entries) => new HistoricalReverseDependencyIndex(Scope, entries).Assess(Scope, Target());

    private static ImpactState StateOf(IReadOnlyList<Impact> results, string id) =>
        Assert.Single(results, result => result.RecordId == id).State;
}
