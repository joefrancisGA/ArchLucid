using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AnalyticalCapabilityRegistryTests
{
    private static EngineRelease Release => new(new(Product.ArchLucid, "review"), 3);
    private static EvidenceSchema Schema => new("normalized-inventory", 2);
    private static Guid BuildId => new("c7d1514e-3bc2-44f2-a9e5-2c0c3347bd25");

    [Fact]
    public void Unsupported_and_explicit_exclusion_are_not_unknown_or_positive_claims()
    {
        var registry = new AnalyticalCapabilityRegistry([RegistrationFor(ConditionedRule())]);

        var unsupported = registry.Lookup(QueryFor() with { ResourceType = "Microsoft.Custom/futureType" }, Present());
        AssertState(unsupported, Applicability.Unsupported, Reason.CapabilityNotDeclared, EvidenceStatus.NotAssessed);
        Assert.Null(unsupported.Declaration);

        var excluded = registry.Lookup(QueryFor(), new(new Dictionary<string, bool> { ["scope.eligible"] = false }, new Dictionary<string, bool>()));
        AssertState(excluded, Applicability.NotApplicable, Reason.ApplicabilityConditionNotMet, EvidenceStatus.NotAssessed);
        Assert.NotNull(excluded.Declaration);

        var missingFact = registry.Lookup(QueryFor(), Present());
        AssertState(missingFact, Applicability.Unknown, Reason.ApplicabilityFactUnknown, EvidenceStatus.Complete);
        Assert.NotNull(missingFact.Declaration);

        var unregistered = registry.Lookup(QueryFor() with { Release = new(new(Product.SecureNow, "review"), 3) }, Present());
        AssertState(unregistered, Applicability.Unknown, Reason.EngineNotRegistered, EvidenceStatus.NotAssessed);
        Assert.Null(unregistered.Deployment);
    }

    [Fact]
    public void Independent_truth_table_separates_evidence_absence_from_unknown_and_applicability()
    {
        var registry = new AnalyticalCapabilityRegistry([RegistrationFor(ConditionedRule())]);
        var facts = new Dictionary<string, bool> { ["scope.eligible"] = true };
        // For expected readiness, collection must exist and one of the two independent
        // sources must be verified. A group is missing only when every alternative was ruled out.
        var cases = new (Dictionary<string, bool> Evidence, EvidenceStatus Expected)[]
        {
            (new(), EvidenceStatus.Unknown),
            (new() { ["collection"] = true, ["secondary"] = true }, EvidenceStatus.Complete),
            (new() { ["collection"] = true, ["primary"] = false }, EvidenceStatus.Unknown),
            (new() { ["collection"] = true, ["primary"] = false, ["secondary"] = false }, EvidenceStatus.Missing),
            (new() { ["collection"] = false, ["secondary"] = true }, EvidenceStatus.Missing),
            (new() { ["primary"] = true }, EvidenceStatus.Unknown),
        };

        foreach (var row in cases)
        {
            var outcome = registry.Lookup(QueryFor(), new(facts, row.Evidence));
            AssertState(outcome, Applicability.Applicable, Reason.Declared, row.Expected);
            Assert.Equal(2, outcome.EvidenceDetails.Count);
        }
    }

    [Fact]
    public void Engine_and_evidence_schema_drift_cannot_inherit_an_older_capability()
    {
        var registry = new AnalyticalCapabilityRegistry([RegistrationFor(ConditionedRule())]);
        var query = QueryFor();

        AssertState(registry.Lookup(query with { Release = Release with { Revision = 2 } }), Applicability.Unknown,
            Reason.EngineVersionMismatch, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { ExpectedModuleBuildId = Guid.Empty }), Applicability.Unknown,
            Reason.EngineBuildMismatch, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { ObservedSchema = Schema with { Revision = 3 } }), Applicability.Unknown,
            Reason.EvidenceSchemaMismatch, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { ObservedSchema = new("other-projection", 2) }), Applicability.Unknown,
            Reason.EvidenceSchemaMismatch, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { ObservedSchema = null }), Applicability.Unknown,
            Reason.EvidenceSchemaMismatch, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { Provider = CloudProvider.Aws }), Applicability.Unsupported,
            Reason.CapabilityNotDeclared, EvidenceStatus.NotAssessed);
        AssertState(registry.Lookup(query with { ResourceType = "Microsoft.Storage/*" }), Applicability.Unknown,
            Reason.InvalidQuery, EvidenceStatus.NotAssessed);
    }

    [Fact]
    public void Registry_rejects_duplicate_conflicting_wildcard_and_mismatched_declarations()
    {
        var rule = ConditionedRule();
        var registration = RegistrationFor(rule);

        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry([registration, registration]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry(
            [RegistrationFor(rule, rule with { ResourceType = rule.ResourceType.ToUpperInvariant() })]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry(
            [RegistrationFor(rule with { ResourceType = "*" })]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry(
            [RegistrationFor(rule with { Conditions = [new("scope.eligible", true), new("SCOPE.ELIGIBLE", false)] })]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry([registration with
        {
            Declaration = registration.Declaration with { Release = Release with { Revision = 2 } },
        }]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry([registration with
        {
            Declaration = registration.Declaration with { SchemaVersion = ContractVersion + 1 },
        }]));
        Assert.Throws<ArgumentException>(() => new AnalyticalCapabilityRegistry([RegistrationFor()]));
    }

    [Fact]
    public void Lookup_is_order_independent_uses_canonical_keys_and_freezes_declarations()
    {
        string[] propertyKeys = ["version", "publicNetworkAccess"];
        string[] sources = ["SECONDARY", "PRIMARY"];
        var rule = ConditionedRule() with { RelevantProperties = propertyKeys, RequiredEvidence = [new(sources), new(["collection"])] };
        var registry = new AnalyticalCapabilityRegistry([RegistrationFor(rule)]);
        propertyKeys[0] = "altered";
        sources[0] = "altered";

        var query = QueryFor();
        var options = new Observations(new Dictionary<string, bool> { ["SCOPE.ELIGIBLE"] = true },
            new Dictionary<string, bool> { ["SECONDARY"] = true, ["COLLECTION"] = true });
        var observed = registry.Lookup(query with
        {
            ResourceType = query.ResourceType.ToUpperInvariant(), SecurityDimension = "DATA",
            Release = new(new(Product.ArchLucid, "REVIEW"), 3),
        }, options);

        AssertState(observed, Applicability.Applicable, Reason.Declared, EvidenceStatus.Complete);
        Assert.Equal(["publicNetworkAccess", "version"], observed.Declaration!.RelevantProperties);
        Assert.Equal(["primary", "secondary"], observed.Declaration.RequiredEvidence[1].AnyOf);

        var conflicting = options with
        {
            VerifiedFacts = new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                ["scope.eligible"] = true, ["SCOPE.ELIGIBLE"] = false,
            },
        };
        AssertState(registry.Lookup(query, conflicting), Applicability.Unknown, Reason.InvalidObservations, EvidenceStatus.NotAssessed);
    }

    private static Rule ConditionedRule() => new(CloudProvider.Azure, "Microsoft.Storage/storageAccounts", "data",
        ["publicNetworkAccess"], [new(["primary", "secondary"]), new(["collection"])], [new("scope.eligible", true)]);

    private static Registration RegistrationFor(params Rule[] rules) =>
        new(new(Release, BuildId), new(ContractVersion, Release, Schema, rules));

    private static Query QueryFor() => new(Release, CloudProvider.Azure, "Microsoft.Storage/storageAccounts", "data", Schema, BuildId);

    private static Observations Present() => new(new Dictionary<string, bool>(),
        new Dictionary<string, bool> { ["collection"] = true, ["primary"] = true });

    private static void AssertState(Assessment result, Applicability applicability, Reason reason, EvidenceStatus evidence)
    {
        Assert.Equal(applicability, result.Applicability);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(evidence, result.Evidence);
    }
}
