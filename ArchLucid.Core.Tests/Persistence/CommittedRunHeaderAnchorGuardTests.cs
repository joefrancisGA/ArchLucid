using ArchLucid.Contracts.Common;
using ArchLucid.Core.Persistence;
using ArchLucid.Persistence.Models;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Persistence;

[Trait("Category", "Unit")]
public sealed class CommittedRunHeaderAnchorGuardTests
{
    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_pre_commit_anchor_changes()
    {
        RunRecord persisted = CreateRun(goldenManifestId: null);
        RunRecord proposed = CreateRun(goldenManifestId: null);
        proposed.ProjectId = "mutated-project";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_commit_transition()
    {
        RunRecord persisted = CreateRun(goldenManifestId: null);
        RunRecord proposed = CreateRun(goldenManifestId: Guid.NewGuid());

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_lifecycle_mutation_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.IsPinned = true;
        proposed.Description = "updated description";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_manifest_version_casing_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.CurrentManifestVersion = "v1.0.0";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.CurrentManifestVersion = "V1.0.0";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_otel_trace_id_casing_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.OtelTraceId = "0123456789abcdef0123456789abcdef";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.OtelTraceId = "0123456789ABCDEF0123456789ABCDEF";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_throws_when_anchor_mutates_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.ContextSnapshotId = Guid.NewGuid();

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().Throw<RunEvidenceAnchorImmutableException>()
            .Which.RunId.Should().Be(persisted.RunId);
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_throws_when_engine_provenance_mutates_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.EngineProvenanceJson = """{"providerKind":"azure-openai"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.EngineProvenanceJson = """{"providerKind":"deterministic"}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().Throw<RunEvidenceAnchorImmutableException>()
            .Which.RunId.Should().Be(persisted.RunId);
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_throws_when_governance_scope_mutates_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[{"policyPackId":"changed"}]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().Throw<RunEvidenceAnchorImmutableException>()
            .Which.RunId.Should().Be(persisted.RunId);
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_engine_provenance_property_order_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.EngineProvenanceJson = """{"providerKind":"azure-openai","modelId":"gpt-4"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.EngineProvenanceJson = """{"modelId":"gpt-4","providerKind":"azure-openai"}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_property_name_casing_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"PackAssignments":[]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_numeric_formatting_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"schemaVersion":1}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"schemaVersion":1.0}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_string_encoded_boolean_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"enabled":true}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"enabled":"true"}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_string_encoded_number_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"schemaVersion":1}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"schemaVersion":"1"}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_object_equivalent_to_null_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"scope":{}}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"scope":null}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_whitespace_padded_property_names_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"label":"x"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{" label ":"x"}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_array_equivalent_to_empty_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":null}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_string_equivalent_to_empty_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[],"label":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[],"label":""}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_property_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[],"optional":null}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_engine_provenance_string_whitespace_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.EngineProvenanceJson = """{"providerKind":"azure-openai"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.EngineProvenanceJson = """{"providerKind":"azure-openai "}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_scalar_equivalent_to_single_element_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packSlug":"enterprise-default"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packSlug":["enterprise-default"]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_boolean_scalar_equivalent_to_single_element_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"enabled":true}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"enabled":[true]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_number_scalar_equivalent_to_single_element_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"version":1}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"version":[1]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_on_synonym_boolean_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"flag":"on"}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"flag":true}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_scalar_equivalent_to_single_element_null_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packSlug":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packSlug":[null]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_numeric_boolean_only_change_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"enabled":1}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"enabled":true}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_string_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"label":""}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_whitespace_string_equivalent_to_null_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"label":" "}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"label":null}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_object_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"scope":{}}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_array_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_object_scalar_equivalent_to_single_element_object_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"scope":{}}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"scope":[{}]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_array_equivalent_to_single_element_empty_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[[]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_empty_array_equivalent_to_double_nested_empty_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":[]}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[[[]]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_scalar_equivalent_to_double_nested_null_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packSlug":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packSlug":[[null]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_scalar_equivalent_to_single_element_empty_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[[]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_omitted_array_equivalent_to_nested_empty_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[[]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_omitted_array_equivalent_to_triple_nested_empty_array_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{"packAssignments":[[[]]]}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_array_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"packAssignments":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Fact]
    public void EnsureAnchorsUnchangedIfCommitted_allows_governance_scope_null_object_equivalent_to_omitted_on_committed_run()
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(goldenManifestId: manifestId);
        persisted.GovernanceScopeJson = """{"scope":null}""";
        RunRecord proposed = CreateRun(goldenManifestId: manifestId);
        proposed.GovernanceScopeJson = """{}""";

        Action act = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Guard_honors_the_committed_posture_anchor_contract(bool changedDoor)
    {
        Guid manifestId = Guid.NewGuid();
        RunRecord persisted = CreateRun(manifestId);
        RunRecord proposed = CreateRun(manifestId);
        DateTime stampedUtc = new(2026, 6, 6, 12, 30, 0, DateTimeKind.Utc);
        persisted.WorkingCareerRehearsalDoor = proposed.WorkingCareerRehearsalDoor = "rehearsal";
        persisted.ExecutePostureCapturedUtc = proposed.ExecutePostureCapturedUtc = stampedUtc;

        CommittedRunHeaderAnchorGuard.HasAnchorMutation(persisted, proposed).Should().BeFalse();

        if (changedDoor)
            proposed.WorkingCareerRehearsalDoor = "career";
        else
            proposed.ExecutePostureCapturedUtc = stampedUtc.AddMinutes(1);

        Action verify = () => CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);
        verify.Should().Throw<RunEvidenceAnchorImmutableException>()
            .Which.RunId.Should().Be(persisted.RunId);
    }

    private static RunRecord CreateRun(Guid? goldenManifestId)
    {
        return new RunRecord
        {
            RunId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            TenantId = Guid.Parse("10101010-1010-1010-1010-101010101010"),
            WorkspaceId = Guid.Parse("20202020-2020-2020-2020-202020202020"),
            ScopeProjectId = Guid.Parse("30303030-3030-3030-3030-303030303030"),
            ProjectId = "anchor-guard-test",
            CreatedUtc = new DateTime(2026, 6, 6, 12, 0, 0, DateTimeKind.Utc),
            ContextSnapshotId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            GoldenManifestId = goldenManifestId,
            StructuralExecutionMode = StructuralExecutionMode.Simulator
        };
    }
}
