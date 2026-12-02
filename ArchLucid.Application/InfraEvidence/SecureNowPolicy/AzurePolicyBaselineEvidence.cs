using System.Globalization;
using System.Text.Json;

using ArchLucid.Application.Findings;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowPolicy;

internal sealed class AzurePolicyBaselineEvidence
{
    private const long MaximumCompanionBytes = 32L * 1024 * 1024;
    private static readonly TimeSpan MaximumEvidenceAge = TimeSpan.FromHours(24);
    private readonly ILookup<string, Assignment> _assignmentsByScope;
    private readonly Dictionary<string, Assignment> _assignmentsById;
    private readonly ILookup<string, JsonElement> _statesByResource;
    private readonly ILookup<string, JsonElement> _exemptions;
    private readonly ILookup<string, JsonElement> _enrollments;
    private readonly bool _declaredLinkCoverage;
    private readonly string? _exemptionCoverageScope;
    private readonly string? _enrollmentCoverageScope;
    private readonly DateTimeOffset _asOf;

    internal AzurePolicyBaselineEvidence(IReadOnlyList<JsonElement> normalized, JsonDocument? policy,
        JsonDocument? compliance, string subscriptionScope, DateTimeOffset capture, DateTimeOffset asOf)
    {
        _asOf = asOf;
        JsonElement policyRoot = policy?.RootElement ?? default;
        var raw = Rows(policyRoot, "policyAssignments").ToLookup(row => Id(row, "id"));
        _assignmentsById = normalized.Select(ParseNormalized)
            .Concat(raw.SelectMany(group => group.Select(ParseFull)))
            .Where(a => a is not null)
            .Select(a => a!)
            .GroupBy(a => a.Id, StringComparer.Ordinal)
            .Select(Reconcile)
            .Where(a => a is not null)
            .ToDictionary(a => a!.Id, a => a!, StringComparer.Ordinal);
        _assignmentsByScope = _assignmentsById.Values.ToLookup(a => a.Scope, StringComparer.Ordinal);
        JsonElement linkEvidence = Property(policyRoot, "policyLinkEvidence");
        _declaredLinkCoverage = linkEvidence.ValueKind != JsonValueKind.Undefined;
        _exemptionCoverageScope = ReadCompleteLinkScope(linkEvidence, "exemptions",
            Property(policyRoot, "policyExemptions"), "/policyexemptions/", subscriptionScope, capture, asOf);
        _enrollmentCoverageScope = ReadCompleteLinkScope(linkEvidence, "enrollments",
            Property(policyRoot, "policyEnrollments"), "/policyenrollments/", subscriptionScope, capture, asOf);
        _exemptions = Links(policyRoot, "policyExemptions");
        _enrollments = Links(policyRoot, "policyEnrollments");

        JsonElement report = compliance?.RootElement ?? default;
        var schema = Property(report, "policyComplianceSchemaVersion");
        bool validReport = schema.ValueKind == JsonValueKind.Number && schema.TryGetInt32(out int version) && version == 1
            && (Id(report, "scope") == subscriptionScope
                || ArmResourceIdNormalizer.IsDescendantOf(Id(report, "scope"), subscriptionScope))
            && Date(report, "collectionTimestampUtc") is DateTimeOffset collected
            && IsFresh(collected, asOf) && IsFresh(collected, capture);
        _statesByResource = (validReport ? Rows(report, "records") : Enumerable.Empty<JsonElement>())
            .Where(row => Date(row, "timestamp") is DateTimeOffset time && IsFresh(time, asOf))
            .Where(row => AzureScopeContains(Id(report, "scope"), Id(row, "resourceId")))
            .ToLookup(row => Id(row, "resourceId"));
    }

    internal IReadOnlyList<AzurePolicyBaselineAssignmentAssessment> AssessAssignments(
        string resourceId, AzurePolicyBaselineControl control, AzureExtractorExtendedResourceRow? resource)
    {
        var states = _statesByResource[resourceId]
            .Where(row => AzurePolicyBaselineSettings.Identify(Text(row, "policyDefinitionId")) == control)
            .Where(row => AssignmentScope(Id(row, "policyAssignmentId")) is string scope
                && scope == Id(row, "policyAssignmentScope")
                && (AzureScopeContains(scope, resourceId) || IsManagementGroup(scope)))
            .ToLookup(row => (Id(row, "policyAssignmentId"), Reference(row)));
        var assignments = ResourceScopes(resourceId).SelectMany(scope => _assignmentsByScope[scope])
            .Concat(states.Select(group => _assignmentsById.GetValueOrDefault(group.Key.Item1))
                .OfType<Assignment>())
            .DistinctBy(a => a.Id);
        Dictionary<(string Id, string Reference), AzurePolicyBaselineAssignmentAssessment> results = [];

        foreach (Assignment assignment in assignments)
        {
            string? reference = ResolveMemberReference(assignment, control);
            if (reference is null)
                continue;

            var state = Latest(states[(assignment.Id, reference)].Where(row =>
                (assignment.Modified is null || Date(row, "timestamp") >= assignment.Modified)
                && (reference.Length == 0 ? Id(row, "policyDefinitionId") == assignment.Definition
                    : Id(row, "policySetDefinitionId") == assignment.Definition)));
            results[(assignment.Id, reference)] = AssessAssignment(resourceId, control, assignment, reference, state, resource);
        }

        foreach (var group in states)
        {
            // Policy Insights alone can describe an uncollected assignment. It cannot add
            // a second definition or initiative member to a known captured assignment.
            if (results.ContainsKey(group.Key) || _assignmentsById.ContainsKey(group.Key.Item1))
                continue;

            JsonElement state = Latest(group);
            string? scope = AssignmentScope(group.Key.Item1);
            if (scope is null || (state.ValueKind != JsonValueKind.Undefined && Id(state, "policyAssignmentScope") != scope))
                continue;

            var reported = Reported(state);
            results[group.Key] = new(group.Key.Item1, scope, EmptyAsNull(group.Key.Item2), resourceId != scope,
                Effect(Text(state, "policyDefinitionAction")), AzurePolicyBaselineEnforcementMode.Unknown,
                AzurePolicyBaselineEnrollment.Unknown,
                reported == AzurePolicyReportedCompliance.Exempt && HasLinkCoverage(_exemptionCoverageScope, resourceId)
                    ? AzurePolicyBaselineEnforcement.Exempt : AzurePolicyBaselineEnforcement.Unknown,
                reported, null, Date(state, "timestamp"));
        }

        return results.OrderBy(p => p.Key.Id, StringComparer.Ordinal)
            .ThenBy(p => p.Key.Reference, StringComparer.Ordinal).Select(p => p.Value).ToArray();
    }

    private static string? ResolveMemberReference(Assignment assignment, AzurePolicyBaselineControl control) =>
        assignment.Definition == AzurePolicyBaselineSettings.BaselineInitiativeId
            ? AzurePolicyBaselineSettings.BaselineReference(control)
            : AzurePolicyBaselineSettings.Identify(assignment.Definition) == control ? string.Empty : null;

    private AzurePolicyBaselineAssignmentAssessment AssessAssignment(string resourceId, AzurePolicyBaselineControl control,
        Assignment assignment, string reference, JsonElement state, AzureExtractorExtendedResourceRow? resource)
    {
        var reported = Reported(state);
        bool syntacticallyInScope = AzureScopeContains(assignment.Scope, resourceId);
        string? observedManagementGroup = reported != AzurePolicyReportedCompliance.Unknown
            && IsManagementGroup(assignment.Scope) ? assignment.Scope : null;
        bool? inherited = syntacticallyInScope || observedManagementGroup is not null
            ? resourceId != assignment.Scope : null;

        var mode = Mode(assignment.Properties);
        var reportedEffect = Effect(Text(state, "policyDefinitionAction"));
        bool hasOverrides = HasConditions(assignment.Properties, "overrides");
        bool supportedVersion = reference.Length == 0 || Text(assignment.Properties, "definitionVersion")
            is null or "1.*.*" or "1.0.*" or "1.0.0-preview";
        var configured = !hasOverrides && supportedVersion ? Effect(reference.Length == 0
            ? Parameter(assignment, "effect", "Audit")
            : Parameter(assignment, reference + "Effect", "Deny"))
            : AzurePolicyBaselineEffect.Unknown;
        var effectEvidence = configured == AzurePolicyBaselineEffect.Unknown ? reportedEffect : configured;

        bool? matchingParameters = control != AzurePolicyBaselineControl.StorageMinimumTls || !supportedVersion ? null
            : reference.Length > 0 ? true // BSM v1 does not expose a TLS-version override.
            : Parameter(assignment, "minimumTlsVersion", "TLS1_2") is string tls
                && AzurePolicyBaselineSettings.ParseTls(tls) is string version ? version == "1.2" : null;
        // Do not infer unenrolled from missing ARM enrollment inventory.
        var enrollment = mode switch
        {
            AzurePolicyBaselineEnforcementMode.Default or AzurePolicyBaselineEnforcementMode.DoNotEnforce =>
                AzurePolicyBaselineEnrollment.NotRequired,
            AzurePolicyBaselineEnforcementMode.Enroll when HasLinkCoverage(_enrollmentCoverageScope, resourceId)
                && _enrollments[assignment.Id].Any(row =>
                LinkTargets(row, resourceId, reference, observedManagementGroup, "/policyenrollments/")
                && AzurePolicyBaselineResourceSelectors.Match(Property(row, "properties"), resource) == true) =>
                AzurePolicyBaselineEnrollment.Enrolled,
            _ => AzurePolicyBaselineEnrollment.Unknown,
        };

        bool excluded = Rows(assignment.Properties, "notScopes").Any(scope =>
            ScopeContains(ArmResourceIdNormalizer.Normalize(Scalar(scope)), resourceId, observedManagementGroup));
        bool? assignmentMatch = AzurePolicyBaselineResourceSelectors.Match(assignment.Properties, resource);
        bool exemptionsCovered = HasLinkCoverage(_exemptionCoverageScope, resourceId);
        bool?[] exemptionMatches = exemptionsCovered
            ? AssessExemptions(assignment.Id, resourceId, reference, observedManagementGroup, resource)
            : [];

        bool actionConflict = configured != AzurePolicyBaselineEffect.Unknown
            && reportedEffect != AzurePolicyBaselineEffect.Unknown && configured != reportedEffect;
        var effective = reported switch
        {
            _ when excluded || assignmentMatch == false => AzurePolicyBaselineEnforcement.Excluded,
            _ when assignmentMatch is null => AzurePolicyBaselineEnforcement.Unknown,
            _ when exemptionMatches.Contains(true) => AzurePolicyBaselineEnforcement.Exempt,
            AzurePolicyReportedCompliance.Exempt when exemptionsCovered && exemptionMatches.Length == 0 =>
                AzurePolicyBaselineEnforcement.Exempt,
            AzurePolicyReportedCompliance.NotApplicable => AzurePolicyBaselineEnforcement.Excluded,
            _ when inherited is null || actionConflict || exemptionMatches.Contains(null) => AzurePolicyBaselineEnforcement.Unknown,
            _ when mode == AzurePolicyBaselineEnforcementMode.DoNotEnforce
                || configured == AzurePolicyBaselineEffect.Disabled => AzurePolicyBaselineEnforcement.NotEnforced,
            // A Policy Insights action does not prove that an unsupported
            // initiative version enforces the same member parameter contract.
            _ when !supportedVersion => AzurePolicyBaselineEnforcement.Unknown,
            _ when !exemptionsCovered || (_declaredLinkCoverage
                && mode == AzurePolicyBaselineEnforcementMode.Enroll && enrollment != AzurePolicyBaselineEnrollment.Enrolled) =>
                AzurePolicyBaselineEnforcement.Unknown,
            _ when reported is not (AzurePolicyReportedCompliance.Compliant or AzurePolicyReportedCompliance.NonCompliant)
                || (hasOverrides && reportedEffect == AzurePolicyBaselineEffect.Unknown) => AzurePolicyBaselineEnforcement.Unknown,
            _ when effectEvidence == AzurePolicyBaselineEffect.Audit => AzurePolicyBaselineEnforcement.AuditOnly,
            _ when effectEvidence == AzurePolicyBaselineEffect.Deny && (mode == AzurePolicyBaselineEnforcementMode.Default
                || enrollment == AzurePolicyBaselineEnrollment.Enrolled) => AzurePolicyBaselineEnforcement.Deny,
            _ => AzurePolicyBaselineEnforcement.Unknown,
        };

        return new(assignment.Id, assignment.Scope, EmptyAsNull(reference), inherited, effectEvidence,
            mode, enrollment, effective, reported, matchingParameters, Date(state, "timestamp"));
    }

    private bool?[] AssessExemptions(string assignmentId, string resourceId, string reference,
        string? managementGroup, AzureExtractorExtendedResourceRow? resource)
    {
        List<bool?> results = [];
        foreach (JsonElement row in _exemptions[assignmentId])
        {
            JsonElement props = Property(row, "properties");
            string? scope = ExtensionScope(Id(row, "id"), "/policyexemptions/");
            if (scope is null || !LinkReferenceMatches(props, reference))
                continue;
            if (ScopeContains(scope, resourceId, managementGroup))
                results.Add(ExemptionMatch(props, resource));
            else if (_declaredLinkCoverage && IsManagementGroup(scope)
                && ExemptionMatch(props, resource) is not false)
                results.Add(null); // ARM returned a possible ancestor, but its applicability is not established.
        }
        return results.ToArray();
    }

    private bool HasLinkCoverage(string? scope, string resourceId) =>
        !_declaredLinkCoverage || (scope is not null && AzureScopeContains(scope, resourceId));

    private static string? ReadCompleteLinkScope(JsonElement evidence, string kind, JsonElement rows,
        string segment, string subscriptionScope, DateTimeOffset capture, DateTimeOffset asOf)
    {
        string scope = Id(evidence, "scope");
        JsonElement metadata = Property(evidence, kind);
        if (!IsNumber(Property(evidence, "schemaVersion"), 1)
            || !AzureScopeContains(subscriptionScope, scope)
            || Text(metadata, "status") != "complete"
            || Date(metadata, "observedAtUtc") is not DateTimeOffset observed
            || !IsFresh(observed, asOf) || (observed - capture).Duration() > MaximumEvidenceAge
            || rows.ValueKind != JsonValueKind.Array || !IsNumber(Property(metadata, "recordCount"), rows.GetArrayLength()))
            return null;

        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string id = Id(row, "id");
            JsonElement properties = Property(row, "properties");
            if (!ids.Add(id)
                || !IsRelatedScope(ExtensionScope(id, segment), scope)
                || !IsRelatedScope(AssignmentScope(Id(properties, "policyAssignmentId")), scope)
                || !IsOptionalArray(properties, "policyDefinitionReferenceIds", JsonValueKind.String)
                || !IsOptionalArray(properties, "resourceSelectors", JsonValueKind.Object))
                return null;
        }
        return scope;
    }

    private static bool IsNumber(JsonElement value, int expected) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int actual) && actual == expected;

    private static bool IsOptionalArray(JsonElement structure, string member, JsonValueKind itemKind)
    {
        JsonElement values = Property(structure, member);
        return IsMissing(values) || (values.ValueKind == JsonValueKind.Array && values.EnumerateArray().All(row =>
            row.ValueKind == itemKind && (itemKind != JsonValueKind.String || !string.IsNullOrWhiteSpace(row.GetString()))));
    }

    private static bool IsRelatedScope(string? candidate, string scope) => candidate is not null
        && (AzureScopeContains(scope, candidate) || AzureScopeContains(candidate, scope) || IsManagementGroup(candidate));

    private bool? ExemptionMatch(JsonElement properties, AzureExtractorExtendedResourceRow? resource)
    {
        JsonElement expiry = Property(properties, "expiresOn");
        bool? active = IsMissing(expiry) ? true
            : ParseDate(Scalar(expiry)) is DateTimeOffset until ? until > _asOf : null;
        return active & AzurePolicyBaselineResourceSelectors.Match(properties, resource);
    }

    private static string? Parameter(Assignment assignment, string name, string defaultValue)
    {
        if (assignment.Properties.ValueKind != JsonValueKind.Object)
            return null;

        JsonElement parameters = Property(assignment.Properties, "parameters");
        if (parameters.ValueKind == JsonValueKind.Undefined)
            parameters = Property(assignment.Properties, "parameter");
        if (assignment.IsFlattened && parameters.ValueKind == JsonValueKind.Undefined)
            return null;
        if (!IsMissing(parameters) && parameters.ValueKind != JsonValueKind.Object)
            return null;
        JsonElement parameter = Property(parameters, name);
        return parameter.ValueKind == JsonValueKind.Undefined ? defaultValue : Text(parameter, "value");
    }

    private static Assignment? Reconcile(IGrouping<string, Assignment> group)
    {
        Assignment first = group.First();
        if (group.Any(a => a.Scope != first.Scope || a.Definition != first.Definition))
            return null;

        JsonElement full = Unique(group.Select(a => a.Properties).Where(p => p.ValueKind == JsonValueKind.Object));
        Assignment? detailing = group.FirstOrDefault(a => a.Properties.ValueKind == JsonValueKind.Object);
        return first with { Properties = full, Modified = detailing?.Modified, IsFlattened = detailing?.IsFlattened ?? false };
    }

    private static Assignment? ParseFull(JsonElement row)
    {
        var props = Property(row, "properties");
        bool flattened = props.ValueKind == JsonValueKind.Undefined && Property(row, "policyDefinitionId").ValueKind == JsonValueKind.String;
        if (flattened)
            props = row;
        string id = Id(row, "id");
        string? scope = AssignmentScope(id);
        string declaredScope = Id(props, "scope");
        string definition = Id(props, "policyDefinitionId");
        return scope is null || definition.Length == 0 || (declaredScope.Length > 0 && declaredScope != scope)
            ? null : new(id, scope, definition, props, Date(Property(row, "systemData"), "lastModifiedAt"), flattened);
    }

    private static Assignment? ParseNormalized(JsonElement row)
    {
        string id = Id(row, "assignmentId");
        string? scope = AssignmentScope(id);
        string definition = Id(row, "policyDefinitionId");
        if (definition.Length == 0)
            definition = Id(row, "policySetDefinitionId");
        return scope is null || definition.Length == 0 || scope != Id(row, "scope")
            ? null : new(id, scope, definition, default, null, false);
    }

    private static JsonElement Latest(IEnumerable<JsonElement> rows)
    {
        var latest = rows.GroupBy(row => Date(row, "timestamp")).MaxBy(group => group.Key);
        if (latest is null)
            return default;

        JsonElement first = latest.First();
        return latest.All(row => Id(row, "policyAssignmentScope") == Id(first, "policyAssignmentScope")
            && Id(row, "policyDefinitionId") == Id(first, "policyDefinitionId")
            && Id(row, "policySetDefinitionId") == Id(first, "policySetDefinitionId")
            && Reported(row) == Reported(first)
            && Effect(Text(row, "policyDefinitionAction")) == Effect(Text(first, "policyDefinitionAction"))) ? first : default;
    }

    private static JsonElement Unique(IEnumerable<JsonElement> rows)
    {
        var distinct = rows.Select(row => row.GetRawText()).Distinct(StringComparer.Ordinal).Take(2).Count();
        return distinct == 1 ? rows.First() : default;
    }

    private static AzurePolicyReportedCompliance Reported(JsonElement state) =>
        Text(state, "complianceState")?.ToUpperInvariant() switch
        {
            "COMPLIANT" => AzurePolicyReportedCompliance.Compliant,
            "NONCOMPLIANT" => AzurePolicyReportedCompliance.NonCompliant,
            "EXEMPT" => AzurePolicyReportedCompliance.Exempt,
            "NOTAPPLICABLE" => AzurePolicyReportedCompliance.NotApplicable,
            _ => AzurePolicyReportedCompliance.Unknown,
        };

    private static AzurePolicyBaselineEffect Effect(string? value) => value?.ToUpperInvariant() switch
    {
        "AUDIT" => AzurePolicyBaselineEffect.Audit,
        "DENY" => AzurePolicyBaselineEffect.Deny,
        "DISABLED" => AzurePolicyBaselineEffect.Disabled,
        _ => AzurePolicyBaselineEffect.Unknown,
    };

    private static AzurePolicyBaselineEnforcementMode Mode(JsonElement props) =>
        props.ValueKind != JsonValueKind.Object ? AzurePolicyBaselineEnforcementMode.Unknown
            : Text(props, "enforcementMode")?.ToUpperInvariant() switch
            {
                "DEFAULT" => AzurePolicyBaselineEnforcementMode.Default,
                "DONOTENFORCE" => AzurePolicyBaselineEnforcementMode.DoNotEnforce,
                "ENROLL" => AzurePolicyBaselineEnforcementMode.Enroll,
                _ when Property(props, "enforcementMode").ValueKind == JsonValueKind.Undefined =>
                    AzurePolicyBaselineEnforcementMode.Default,
                _ => AzurePolicyBaselineEnforcementMode.Unknown,
            };

    private static ILookup<string, JsonElement> Links(JsonElement root, string name) =>
        Rows(root, name).ToLookup(row => Id(Property(row, "properties"), "policyAssignmentId"));

    private static bool LinkTargets(JsonElement row, string resourceId, string reference, string? managementGroup, string segment)
    {
        JsonElement props = Property(row, "properties");
        string? scope = ExtensionScope(Id(row, "id"), segment);
        return scope is not null && ScopeContains(scope, resourceId, managementGroup) && LinkReferenceMatches(props, reference);
    }

    private static bool LinkReferenceMatches(JsonElement props, string reference)
    {
        var references = Property(props, "policyDefinitionReferenceIds");
        return IsMissing(references) || (references.ValueKind == JsonValueKind.Array
            && (references.GetArrayLength() == 0 || (reference.Length > 0
                && references.EnumerateArray().Any(row => Scalar(row) == reference))));
    }

    private static IEnumerable<string> ResourceScopes(string resourceId)
    {
        yield return resourceId;
        yield return "/";
        const string providers = "/providers/";
        int groupEnd = resourceId.IndexOf(providers, StringComparison.Ordinal);
        if (groupEnd > 0)
            yield return resourceId[..groupEnd];
        int subscriptionEnd = resourceId.IndexOf('/', "/subscriptions/".Length);
        if (subscriptionEnd > 0)
            yield return resourceId[..subscriptionEnd];
    }

    private static bool IsManagementGroup(string scope) =>
        scope.StartsWith("/providers/microsoft.management/managementgroups/", StringComparison.Ordinal);

    private static bool ScopeContains(string scope, string resourceId, string? observedManagementGroup) =>
        AzureScopeContains(scope, resourceId) || scope == observedManagementGroup;

    private static bool AzureScopeContains(string scope, string resourceId) =>
        scope == resourceId || scope == "/" || ArmResourceIdNormalizer.IsDescendantOf(resourceId, scope);

    private static string? AssignmentScope(string id) => ExtensionScope(id, "/policyassignments/");

    private static string? ExtensionScope(string id, string segment)
    {
        string prefix = "/providers/microsoft.authorization" + segment;
        int index = id.LastIndexOf(prefix, StringComparison.Ordinal);
        if (index < 0 || index + prefix.Length >= id.Length || id.IndexOf('/', index + prefix.Length) >= 0)
            return null;
        return index == 0 ? "/" : id[..index];
    }

    private static bool IsMissing(JsonElement element) =>
        element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null;

    private static bool HasConditions(JsonElement row, string name)
    {
        JsonElement item = Property(row, name);
        return !IsMissing(item) && (item.ValueKind != JsonValueKind.Array || item.GetArrayLength() != 0);
    }

    private static string? EmptyAsNull(string value) => value.Length == 0 ? null : value;
    private static string Reference(JsonElement state) => Text(state, "policyDefinitionReferenceId") ?? string.Empty;
    internal static string Id(JsonElement row, string property)
    {
        string? value = Text(row, property);
        return value == "/" ? value : ArmResourceIdNormalizer.Normalize(value);
    }
    internal static DateTimeOffset? Date(JsonElement row, string property) => ParseDate(Text(row, property));
    private static DateTimeOffset? ParseDate(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : null;
    internal static bool IsFresh(DateTimeOffset timestamp, DateTimeOffset asOf) =>
        timestamp <= asOf && asOf - timestamp <= MaximumEvidenceAge;
    internal static string? Text(JsonElement row, string property) => Scalar(Property(row, property));
    private static string? Scalar(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!.Trim() : null;
    internal static JsonElement Property(JsonElement row, string name)
    {
        if (row.ValueKind != JsonValueKind.Object)
            return default;
        if (row.TryGetProperty(name, out JsonElement value))
            return value;
        foreach (var property in row.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                return property.Value;
        return default;
    }
    private static IEnumerable<JsonElement> Rows(JsonElement row, string property) =>
        Property(row, property) is { ValueKind: JsonValueKind.Array } array ? array.EnumerateArray() : [];

    internal static JsonDocument? ReadCompanion(byte[] bytes, string name)
    {
        string? json = AzureInventoryZipJsonEntryReader.TryReadEntry(bytes, name, MaximumCompanionBytes);
        if (json is null)
            return null;
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Assignment(string Id, string Scope, string Definition, JsonElement Properties,
        DateTimeOffset? Modified, bool IsFlattened);
}
