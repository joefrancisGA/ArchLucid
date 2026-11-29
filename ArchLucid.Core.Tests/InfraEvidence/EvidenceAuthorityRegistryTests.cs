using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;
using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority;

using AuthorityReason = ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority.Reason;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceAuthorityRegistryTests
{
    private static DateTimeOffset AsOf => new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static Guid Resource => Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001");
    private static Guid Build => Guid.Parse("aaaaaaaa-0000-4000-8000-000000000002");
    private static EvidenceSchema CapabilitySchema => new("azure-inventory", 1);
    private static EvidenceSchema ReceiptSchema => new("storage-arm-observation", 7);
    private static Claim Storage => new(CloudProvider.Azure, "Microsoft.Storage/storageAccounts", "allowBlobPublicAccess",
        AssertionState.Observed, EvidencePlane.ControlPlane);
    private static ProjectScopeKey Project => ProjectScopeKey.Create(
        Guid.Parse("01000000-0000-4000-8000-000000000011"), Guid.Parse("01000000-0000-4000-8000-000000000012"),
        Guid.Parse("01000000-0000-4000-8000-000000000013"));
    private static ResourceAnalysisCoverage.Binding Binding => new(
        ProjectSnapshotScopeKey.Create(Project, Guid.Parse("01000000-0000-4000-8000-000000000014")), new string('a', 64));

    [Fact]
    public void Stronger_eligible_source_wins_over_a_newer_contradictory_source()
    {
        var registry = Registry(RuleFor("primary", 1), RuleFor("secondary", 2));
        var first = Receipt("primary", "reference-a", "false") with { ObservedAt = AsOf.AddHours(-2) };
        var second = Receipt("secondary", "reference-b", "true") with { ObservedAt = AsOf.AddMinutes(-1) };

        foreach (EvidenceReceipt[] input in new[] { new[] { first, second }, new[] { second, first } })
        {
            var result = registry.Assess(Request(), input);
            Assert.True(result.IsResolved);
            Assert.Equal("false", result.Value);
            Assert.Equal(["reference-a"], result.EvidenceReferences);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Equal_precedence_disagreement_is_unresolved_even_if_one_read_is_newer(bool reverse)
    {
        var registry = Registry(RuleFor("a"), RuleFor("b"));
        var a = Receipt("a", "a-ref", "true") with { ObservedAt = AsOf.AddHours(-2) };
        var b = Receipt("b", "b-ref", "false");

        AssertUnresolved(registry.Assess(Request(), reverse ? [b, a] : [a, b]), AuthorityReason.EqualPrecedenceDisagreement);
    }

    [Fact]
    public void Agreement_preserves_both_eligible_references_in_stable_order()
    {
        var registry = Registry(RuleFor("a"), RuleFor("b"));
        var a = Receipt("A", "z-ref", "false");
        var b = Receipt("b", "a-ref", "false");

        var result = registry.Assess(Request(), [a, b, a]);

        Assert.Equal("false", result.Value);
        Assert.Equal(["a-ref", "z-ref"], result.EvidenceReferences);
    }

    [Fact]
    public void Same_receipt_cannot_claim_two_source_identities_even_at_different_precedence()
    {
        var registry = Registry(RuleFor("primary"), RuleFor("secondary", 2));

        AssertUnresolved(registry.Assess(Request(),
            [Receipt("primary", "same-ref", "true"), Receipt("secondary", "same-ref", "false")]),
            AuthorityReason.AmbiguousEvidence);
    }

    [Theory]
    [InlineData("permission")]
    [InlineData("provenance")]
    [InlineData("partial")]
    [InlineData("inference")]
    [InlineData("derived")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("not-yet-applicable")]
    [InlineData("expired-at-boundary")]
    [InlineData("schema-version")]
    [InlineData("schema-id")]
    [InlineData("unknown-source")]
    [InlineData("blank-value")]
    public void Ineligible_evidence_cannot_win_or_claim_absence(string fault)
    {
        var primary = Receipt("primary", "must-not-leak", "true");
        var bad = fault switch
        {
            "permission" => primary with { CollectionPermissionVerified = false },
            "provenance" => primary with { ProvenanceVerified = false },
            "partial" => primary with { Completeness = EvidenceStatus.Unknown },
            "inference" => primary with { Provenance = ProvenanceKind.AiInference },
            "derived" => primary with { Provenance = ProvenanceKind.DerivedFact },
            "stale" => primary with { ObservedAt = AsOf.AddDays(-2) },
            "future" => primary with { ObservedAt = AsOf.AddTicks(1) },
            "not-yet-applicable" => primary with { ApplicableFrom = AsOf.AddTicks(1) },
            "expired-at-boundary" => primary with { ApplicableUntil = AsOf },
            "schema-version" => primary with { Schema = ReceiptSchema with { Revision = 8 } },
            "schema-id" => primary with { Schema = new("other-evidence", 7) },
            "unknown-source" => primary with { Source = "authenticated-but-not-authoritative" },
            "blank-value" => primary with { Value = "" },
            _ => throw new ArgumentOutOfRangeException(nameof(fault)),
        };

        var registry = Registry(RuleFor("primary"), RuleFor("fallback", 2));
        AssertUnresolved(registry.Assess(Request(), [bad]), AuthorityReason.NoEligibleEvidence);

        var outcome = registry.Assess(Request(), [bad, Receipt("fallback", "scoped-reference", "false")]);
        Assert.Equal("false", outcome.Value);
        Assert.Equal(["scoped-reference"], outcome.EvidenceReferences);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("snapshot")]
    [InlineData("fingerprint")]
    [InlineData("resource")]
    public void Out_of_scope_receipt_contributes_neither_values_nor_conflicts(string fault)
    {
        var snapshot = Binding.Scope.SnapshotId;
        var other = Guid.NewGuid();
        var scope = fault switch
        {
            "tenant" => ProjectScopeKey.Create(other, Project.WorkspaceId, Project.ProjectId),
            "workspace" => ProjectScopeKey.Create(Project.TenantId, other, Project.ProjectId),
            "project" => ProjectScopeKey.Create(Project.TenantId, Project.WorkspaceId, other),
            _ => Project,
        };
        var outside = Receipt("source", "private-reference", "true") with
        {
            Binding = new(ProjectSnapshotScopeKey.Create(scope, fault == "snapshot" ? other : snapshot),
                fault == "fingerprint" ? new string('b', 64) : Binding.EvidenceFingerprint),
            CloudResourceId = fault == "resource" ? other : Resource,
        };
        var registry = Registry(RuleFor("source"));

        AssertUnresolved(registry.Assess(Request(), [outside]), AuthorityReason.NoEligibleEvidence);
        var scoped = registry.Assess(Request(), [outside, Receipt("source", "allowed-reference", "false")]);
        Assert.Equal("false", scoped.Value);
        Assert.Equal(["allowed-reference"], scoped.EvidenceReferences);
    }

    [Fact]
    public void Distinct_semantics_and_plane_do_not_inherit_control_plane_precedence()
    {
        var registry = Registry(RuleFor("source"));
        var receipt = Receipt("source", "known-arm-row", "true");

        foreach (Claim other in new[] { Storage with { State = AssertionState.Desired },
                     Storage with { State = AssertionState.Effective }, Storage with { Plane = EvidencePlane.DataPlane } })
        {
            AssertUnresolved(registry.Assess(Request() with { Claim = other }, [receipt]), AuthorityReason.NoApplicableRule);
            AssertUnresolved(registry.Assess(Request(), [receipt with { Claim = other }]), AuthorityReason.NoEligibleEvidence);
        }

        AssertUnresolved(registry.Assess(Request(), [receipt with { Claim = Storage with { Property = "publicNetworkAccess" } }]),
            AuthorityReason.NoEligibleEvidence);
    }

    [Fact]
    public void An_explicit_effective_data_plane_rule_can_resolve_only_its_own_claim()
    {
        var effective = Storage with { State = AssertionState.Effective, Plane = EvidencePlane.DataPlane };
        var registry = Registry(RuleFor("arm"), RuleFor("probe") with { Claim = effective });
        var receipt = Receipt("probe", "scoped-probe-receipt", "false") with { Claim = effective };

        Assert.Equal("false", registry.Assess(Request() with { Claim = effective }, [receipt]).Value);
        AssertUnresolved(registry.Assess(Request(), [receipt]), AuthorityReason.NoEligibleEvidence);
    }

    [Fact]
    public void Start_is_inclusive_end_is_exclusive_and_revisions_cannot_be_substituted()
    {
        var registry = Registry(RuleFor("source") with { StartsAt = AsOf, EndsAt = AsOf.AddMinutes(1) });
        var receipt = Receipt("source", "artifact", "false");

        Assert.True(registry.Assess(Request(), [receipt]).IsResolved);
        AssertUnresolved(registry.Assess(Request() with { AsOf = AsOf.AddTicks(-1) }, [receipt]), AuthorityReason.NoApplicableRule);
        AssertUnresolved(registry.Assess(Request() with { AsOf = AsOf.AddMinutes(1) }, [receipt]), AuthorityReason.NoApplicableRule);
        AssertUnresolved(registry.Assess(Request() with { PolicyRevision = 2 }, [receipt]), AuthorityReason.PolicyRevisionMismatch);
    }

    [Fact]
    public void Capability_schema_build_and_applicability_cannot_be_guessed()
    {
        var registry = Registry(RuleFor("source"));
        var query = Request();
        EvidenceReceipt[] receipts = [Receipt("source", "artifact", "false")];

        AssertUnresolved(registry.Assess(query with { Capability = query.Capability with { ExpectedModuleBuildId = null } }, receipts),
            AuthorityReason.InvalidQuery);
        AssertUnresolved(registry.Assess(query with { Capability = query.Capability with { ExpectedModuleBuildId = Guid.NewGuid() } }, receipts),
            AuthorityReason.CapabilityUnverified);
        AssertUnresolved(registry.Assess(query with { Capability = query.Capability with { ObservedSchema = CapabilitySchema with { Revision = 2 } } }, receipts),
            AuthorityReason.CapabilityUnverified);
        AssertUnresolved(registry.Assess(query with { CapabilityEvidence = null }, receipts), AuthorityReason.CapabilityUnverified);
    }

    [Fact]
    public void Capability_facts_for_a_different_project_snapshot_or_resource_cannot_qualify_a_local_receipt()
    {
        var registry = Registry(RuleFor("source"));
        var query = Request();
        var proof = query.CapabilityEvidence!;
        var foreign = ProjectScopeKey.Create(Guid.NewGuid(), Project.WorkspaceId, Project.ProjectId);
        EvidenceReceipt[] receipts = [Receipt("source", "local-receipt", "true")];

        AssertUnresolved(registry.Assess(query with
        {
            CapabilityEvidence = proof with
            {
                Binding = new(ProjectSnapshotScopeKey.Create(foreign, Binding.Scope.SnapshotId), Binding.EvidenceFingerprint),
            },
        }, receipts), AuthorityReason.CapabilityUnverified);
        AssertUnresolved(registry.Assess(query with
        {
            CapabilityEvidence = proof with { CloudResourceId = Guid.NewGuid() },
        }, receipts), AuthorityReason.CapabilityUnverified);
    }

    [Fact]
    public void An_upgraded_receipt_schema_requires_its_own_policy_revision()
    {
        var v1 = Registry(RuleFor("source"));
        var schemaV2 = ReceiptSchema with { Revision = 8 };
        var v2 = new EvidenceAuthorityRegistry(Capabilities(), 2, [RuleFor("source") with { Schema = schemaV2 }]);
        var old = Receipt("source", "old-schema", "false");
        var upgraded = Receipt("source", "new-schema", "true") with { Schema = schemaV2 };
        var query = Request();

        Assert.True(v1.Assess(query, [old]).IsResolved);
        AssertUnresolved(v1.Assess(query, [upgraded]), AuthorityReason.NoEligibleEvidence);
        AssertUnresolved(v2.Assess(query, [upgraded]), AuthorityReason.PolicyRevisionMismatch);
        AssertUnresolved(v2.Assess(query with { PolicyRevision = 2 }, [old]), AuthorityReason.NoEligibleEvidence);
        Assert.Equal("true", v2.Assess(query with { PolicyRevision = 2 }, [upgraded]).Value);
    }

    [Fact]
    public void Registry_rejects_conflicting_declarations_after_canonicalization()
    {
        var rule = RuleFor("source");
        Assert.Throws<ArgumentException>(() => Registry(rule, rule with { Source = "SOURCE", Precedence = 2 }));
        Assert.Throws<ArgumentException>(() => Registry(rule with { RequiredProvenance = ProvenanceKind.AiInference }));
        Assert.Throws<ArgumentException>(() => Registry(rule with { EndsAt = rule.StartsAt }));
        Assert.Throws<ArgumentException>(() => Registry(rule with { Claim = Storage with { ResourceType = "Microsoft.Storage/*" } }));
    }

    private static void AssertUnresolved(EvidenceAuthority.Assessment result, AuthorityReason reason)
    {
        Assert.False(result.IsResolved);
        Assert.Equal(reason, result.Reason);
        Assert.Null(result.Value);
        Assert.Empty(result.EvidenceReferences);
    }

    private static EngineRelease Release => new(new(Product.ArchLucid, "test-engine"), 3);

    private static EvidenceAuthorityRegistry Registry(params SourceRule[] rules) =>
        new(Capabilities(), 1, rules);

    private static AnalyticalCapabilityRegistry Capabilities() => new(
        [
            new(new(Release, Build), new(ContractVersion, Release, CapabilitySchema,
            [
                new(CloudProvider.Azure, Storage.ResourceType, "data-protection", [Storage.Property],
                    [new(["verified-storage-record"])], []),
            ])),
        ]);

    private static SourceRule RuleFor(string source, int precedence = 1) =>
        new(Storage, source, ReceiptSchema, ProvenanceKind.ObservedFact, precedence, AsOf.AddDays(-10), null, TimeSpan.FromHours(6));

    private static EvidenceAuthority.Query Request() =>
        new(1, Binding, Resource, Storage, AsOf,
            new(Release, CloudProvider.Azure, Storage.ResourceType, "data-protection", CapabilitySchema, Build),
            new(Binding, Resource, new(new Dictionary<string, bool>(),
                new Dictionary<string, bool> { ["verified-storage-record"] = true })));

    private static EvidenceReceipt Receipt(string source, string reference, string value) =>
        new(Binding, Resource, Storage, source, ReceiptSchema, ProvenanceKind.ObservedFact, reference, value,
            true, true, EvidenceStatus.Complete, AsOf.AddHours(-1), AsOf.AddHours(-1), AsOf.AddHours(1));
}
