using System.Collections.Frozen;

using ArchLucid.Contracts.Common;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Immutable metadata lookup. It does not invoke engines, evaluate controls, or assert complete product coverage.</summary>
public sealed class AnalyticalCapabilityRegistry
{
    private const int MaxRegistrations = 512;
    private const int MaxRulesPerEngine = 2_048;
    private const int MaxRuleItems = 128;
    private const int MaxObservationKeys = 4_096;

    private readonly FrozenDictionary<EngineKey, Registration> registrations;
    private readonly FrozenDictionary<(EngineKey Engine, CloudProvider Provider, string ResourceType, string Dimension), Rule> rules;

    public AnalyticalCapabilityRegistry(IEnumerable<Registration> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Dictionary<EngineKey, Registration> owners = [];
        Dictionary<(EngineKey, CloudProvider, string, string), Rule> entries = [];

        foreach (var value in source.Take(MaxRegistrations + 1))
        {
            if (owners.Count >= MaxRegistrations)
                throw Invalid("Too many registered engines.");

            if (value is not { Deployment.Release: { } release, Declaration: { } declaration }
                || value.Deployment.ModuleBuildId == Guid.Empty || !ValidRelease(release)
                || !ValidRelease(declaration.Release) || Normalize(release) != Normalize(declaration.Release)
                || declaration.SchemaVersion != ContractVersion
                || !ValidSchema(declaration.EvidenceSchema)
                || declaration.Rules is not { Count: > 0 and <= MaxRulesPerEngine })
                throw Invalid("A declaration is invalid or does not bind to the deployed engine release.");

            var deployment = value.Deployment with { Release = Normalize(release) };
            List<Rule> validated = [];

            foreach (var raw in declaration.Rules)
            {
                var rule = NormalizeRule(raw);

                if (!entries.TryAdd((deployment.Release.Engine, rule.Provider, rule.ResourceType, rule.SecurityDimension), rule))
                    throw Invalid("Duplicate or conflicting declaration for an engine, provider, resource type and dimension.");

                validated.Add(rule);
            }

            var normalized = declaration with
            {
                Release = deployment.Release,
                EvidenceSchema = CanonicalSchema(declaration.EvidenceSchema),
                Rules = Freeze(validated.OrderBy(r => r.Provider).ThenBy(r => r.ResourceType, StringComparer.Ordinal)
                    .ThenBy(r => r.SecurityDimension, StringComparer.Ordinal)),
            };

            if (!owners.TryAdd(deployment.Release.Engine, new(deployment, normalized)))
                throw Invalid("Duplicate deployed analytical engine identity.");
        }

        registrations = owners.ToFrozenDictionary();
        rules = entries.ToFrozenDictionary();
        Registrations = Freeze(owners.Values.OrderBy(r => r.Deployment.Release.Engine.Product)
            .ThenBy(r => r.Deployment.Release.Engine.Id, StringComparer.Ordinal));
    }

    public IReadOnlyList<Registration> Registrations { get; }

    public Assessment Lookup(Query query, Observations? observations = null)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!ValidRelease(query.Release) || !ValidProvider(query.Provider) || !ValidIdentifier(query.ResourceType, allowSlash: true)
            || !ValidIdentifier(query.SecurityDimension))
            return Unknown(Reason.InvalidQuery);

        var requested = Normalize(query.Release);

        if (!registrations.TryGetValue(requested.Engine, out var owned))
            return Unknown(Reason.EngineNotRegistered);

        if (requested.Revision != owned.Deployment.Release.Revision)
            return Unknown(Reason.EngineVersionMismatch, owned);

        if (query.ExpectedModuleBuildId is { } build && build != owned.Deployment.ModuleBuildId)
            return Unknown(Reason.EngineBuildMismatch, owned);

        if (!ValidSchema(query.ObservedSchema) || CanonicalSchema(query.ObservedSchema!) != owned.Declaration.EvidenceSchema)
            return Unknown(Reason.EvidenceSchemaMismatch, owned);

        if (!rules.TryGetValue((requested.Engine, query.Provider, Canonical(query.ResourceType), Canonical(query.SecurityDimension)), out var rule))
            return new(Applicability.Unsupported, Reason.CapabilityNotDeclared, owned.Deployment, owned.Declaration.EvidenceSchema,
                null, EvidenceStatus.NotAssessed, []);

        if (!TryReadObservations(observations?.VerifiedFacts, out var facts)
            || !TryReadObservations(observations?.VerifiedEvidence, out var verified))
            return Unknown(Reason.InvalidObservations, owned);

        bool unknownFact = false;

        foreach (var condition in rule.Conditions)
        {
            bool? observed = ReadObservation(facts, condition.VerifiedFact);

            if (observed.HasValue && observed.Value != condition.RequiredValue)
                return new(Applicability.NotApplicable, Reason.ApplicabilityConditionNotMet, owned.Deployment,
                    owned.Declaration.EvidenceSchema, rule, EvidenceStatus.NotAssessed, []);

            unknownFact |= !observed.HasValue;
        }

        var evidence = Freeze(rule.RequiredEvidence.Select(group => new EvidenceRequirement(group,
            AssessEvidence(group, verified))));
        EvidenceStatus status = evidence.Any(row => row.Status == EvidenceStatus.Missing) ? EvidenceStatus.Missing
            : evidence.Any(row => row.Status == EvidenceStatus.Unknown) ? EvidenceStatus.Unknown : EvidenceStatus.Complete;
        return new(unknownFact ? Applicability.Unknown : Applicability.Applicable,
            unknownFact ? Reason.ApplicabilityFactUnknown : Reason.Declared,
            owned.Deployment, owned.Declaration.EvidenceSchema, rule, status, evidence);
    }

    private static Rule NormalizeRule(Rule raw)
    {
        if (raw is null || !ValidProvider(raw.Provider) || !ValidIdentifier(raw.ResourceType, allowSlash: true)
            || !ValidIdentifier(raw.SecurityDimension)
            || raw.RelevantProperties is not { Count: <= MaxRuleItems }
            || raw.RequiredEvidence is not { Count: > 0 and <= MaxRuleItems }
            || raw.Conditions is not { Count: <= MaxRuleItems })
            throw Invalid("Invalid analytical capability rule.");

        var properties = NormalizeKeys(raw.RelevantProperties, preserveSpelling: true);
        List<EvidenceGroup> groups = [];
        HashSet<string> groupKeys = new(StringComparer.Ordinal);

        foreach (var group in raw.RequiredEvidence)
        {
            if (group?.AnyOf is not { Count: > 0 and <= MaxRuleItems })
                throw Invalid("An evidence group must declare at least one bounded alternative.");

            var keys = NormalizeKeys(group.AnyOf);

            if (!groupKeys.Add(string.Join(",", keys)))
                throw Invalid("Duplicate evidence requirement group.");

            groups.Add(new(keys));
        }

        var conditionNames = NormalizeKeys(raw.Conditions.Select(c => c?.VerifiedFact ?? string.Empty).ToArray());
        var byName = raw.Conditions.ToDictionary(c => Canonical(c.VerifiedFact), c => c.RequiredValue, StringComparer.Ordinal);
        return raw with
        {
            ResourceType = Canonical(raw.ResourceType), SecurityDimension = Canonical(raw.SecurityDimension),
            RelevantProperties = properties,
            RequiredEvidence = Freeze(groups.OrderBy(g => string.Join(",", g.AnyOf), StringComparer.Ordinal)),
            Conditions = Freeze(conditionNames.Select(key => new ApplicabilityCondition(key, byName[key]))),
        };
    }

    private static IReadOnlyList<string> NormalizeKeys(IReadOnlyList<string> values, bool preserveSpelling = false)
    {
        HashSet<string> unique = new(StringComparer.Ordinal);

        foreach (string key in values)
        {
            if (!ValidIdentifier(key) || !unique.Add(Canonical(key)))
                throw Invalid("A rule contains an invalid, duplicate or conflicting key.");
        }

        return Freeze((preserveSpelling ? values : unique.AsEnumerable()).Order(StringComparer.Ordinal));
    }

    private static EvidenceStatus AssessEvidence(EvidenceGroup group, IReadOnlyDictionary<string, bool>? values)
    {
        bool unknown = false;

        foreach (string key in group.AnyOf)
        {
            bool? value = ReadObservation(values, key);

            if (value is true)
                return EvidenceStatus.Complete;

            unknown |= !value.HasValue;
        }

        return unknown ? EvidenceStatus.Unknown : EvidenceStatus.Missing;
    }

    private static bool TryReadObservations(IReadOnlyDictionary<string, bool>? source, out Dictionary<string, bool>? values)
    {
        values = null;

        if (source is null || source.Count == 0)
            return true;

        if (source.Count > MaxObservationKeys)
            return false;

        values = new(StringComparer.Ordinal);

        foreach (var entry in source)
        {
            if (!ValidIdentifier(entry.Key) || !values.TryAdd(Canonical(entry.Key), entry.Value))
                return false;
        }

        return true;
    }

    private static bool? ReadObservation(IReadOnlyDictionary<string, bool>? values, string key) =>
        values is not null && values.TryGetValue(key, out bool observed) ? observed : null;

    private static Assessment Unknown(Reason reason, Registration? owned = null) =>
        new(Applicability.Unknown, reason, owned?.Deployment, owned?.Declaration.EvidenceSchema,
            null, EvidenceStatus.NotAssessed, []);

    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> values) => Array.AsReadOnly(values.ToArray());

    private static EngineRelease Normalize(EngineRelease release) =>
        release with { Engine = release.Engine with { Id = Canonical(release.Engine.Id) } };

    private static EvidenceSchema CanonicalSchema(EvidenceSchema schema) => schema with { Id = Canonical(schema.Id) };
    private static string Canonical(string value) => value.ToLowerInvariant();

    private static bool ValidRelease(EngineRelease? value) =>
        value is { Revision: > 0, Engine: { Product: Product.ArchLucid or Product.SecureNow } engine }
        && ValidIdentifier(engine.Id);

    private static bool ValidSchema(EvidenceSchema? value) => value is { Revision: > 0 } && ValidIdentifier(value.Id);
    private static bool ValidProvider(CloudProvider value) => value is CloudProvider.Azure or CloudProvider.Aws or CloudProvider.Gcp;

    private static bool ValidIdentifier(string? value, bool allowSlash = false) => value is { Length: > 0 and <= 192 }
        && value.All(c => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-' or '_' or '.'
            || (allowSlash && c == '/'));

    private static ArgumentException Invalid(string message) => new(message, "source");
}
