using System.Collections.ObjectModel;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Stable row collections and lazily prepared, read-only indexes for one analysis input.</summary>
internal sealed class SecureNowAnalysisSnapshot
{
    private readonly Lazy<IReadOnlyDictionary<string, AzureInventoryResourceRecord>> _resourcesByArmId;
    private readonly Lazy<IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>>> _tagsByRowId;
    private readonly Lazy<IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>>> _propertiesByRowId;
    private readonly Lazy<IReadOnlyDictionary<string, Guid>> _cloudResourceIdsByArmId;
    private readonly Lazy<IReadOnlyDictionary<Guid, string?>> _resourceTypesByCloudResourceId;

    public SecureNowAnalysisSnapshot(AzureInventorySnapshotDetailReadModel source)
    {
        // Topology needs one node per ARM ID, but evidence coverage must see every captured row.
        EvidenceSnapshot = source;
        var duplicateGroups = source.Resources.GroupBy(resource => ArmResourceIdNormalizer.Normalize(resource.AzureResourceId),
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Key.Length > 0 && group.Skip(1).Any()).ToArray();
        var canonical = duplicateGroups.Select(group => group.MinBy(resource => resource.ResourceRowId)!).ToArray();
        var duplicateRowIds = duplicateGroups.SelectMany(group => group).Select(resource => resource.ResourceRowId).ToHashSet();
        var byRow = source.Properties.ToLookup(property => property.ResourceRowId);
        var properties = source.Properties.Where(property => !duplicateRowIds.Contains(property.ResourceRowId)).ToList();

        for (int i = 0; i < duplicateGroups.Length; i++)
        {
            var group = duplicateGroups[i];
            int rowCount = group.Count();

            foreach (var values in group.SelectMany(resource => byRow[resource.ResourceRowId])
                         .GroupBy(property => property.PropertyKey, StringComparer.OrdinalIgnoreCase))
            {
                var first = values.First();

                if (values.Select(value => value.ResourceRowId).Distinct().Count() != rowCount
                    || values.Any(value => value.IsRedacted != first.IsRedacted
                        || !string.Equals(value.PropertyValue, first.PropertyValue, StringComparison.Ordinal)))
                    continue;

                properties.Add(new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = canonical[i].ResourceRowId, PropertyKey = first.PropertyKey,
                    PropertyValue = first.PropertyValue, IsRedacted = first.IsRedacted,
                });
            }
        }

        Snapshot = new AzureInventorySnapshotDetailReadModel
        {
            Header = source.Header,
            Resources = Array.AsReadOnly(source.Resources.Where(resource => !duplicateRowIds.Contains(resource.ResourceRowId))
                .Concat(canonical).ToArray()),
            Properties = properties.AsReadOnly(),
            Tags = Array.AsReadOnly(source.Tags.ToArray()),
            Relationships = Array.AsReadOnly(source.Relationships.ToArray()),
            AdfExternalSources = Array.AsReadOnly(source.AdfExternalSources.ToArray()),
            RoleAssignments = Array.AsReadOnly(source.RoleAssignments.ToArray()),
            Diagnostics = Array.AsReadOnly(source.Diagnostics.ToArray()),
            DefenderSummaries = Array.AsReadOnly(source.DefenderSummaries.ToArray()),
            DefenderPricings = Array.AsReadOnly(source.DefenderPricings.ToArray()),
            DefenderScoreControls = Array.AsReadOnly(source.DefenderScoreControls.ToArray()),
            DefenderAssessments = Array.AsReadOnly(source.DefenderAssessments.ToArray()),
            DefenderAssessmentCounts = Array.AsReadOnly(source.DefenderAssessmentCounts.ToArray()),
            DefenderSecurityContacts = Array.AsReadOnly(source.DefenderSecurityContacts.ToArray()),
            DefenderGovernanceAssignments = Array.AsReadOnly(source.DefenderGovernanceAssignments.ToArray()),
            DefenderComplianceStandards = Array.AsReadOnly(source.DefenderComplianceStandards.ToArray()),
            DefenderComplianceControls = Array.AsReadOnly(source.DefenderComplianceControls.ToArray()),
            DefenderAlerts = Array.AsReadOnly(source.DefenderAlerts.ToArray()),
            DefenderAttackPaths = Array.AsReadOnly(source.DefenderAttackPaths.ToArray()),
            DefenderVulnerabilityCounts = Array.AsReadOnly(source.DefenderVulnerabilityCounts.ToArray()),
            DefenderVulnerabilityFindings = Array.AsReadOnly(source.DefenderVulnerabilityFindings.ToArray()),
        };
        _resourcesByArmId = new(() => new ReadOnlyDictionary<string, AzureInventoryResourceRecord>(Snapshot.Resources.ToDictionary(
            resource => resource.AzureResourceId, StringComparer.OrdinalIgnoreCase)));
        _tagsByRowId = new(() => new ReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>>(Snapshot.Tags.GroupBy(tag => tag.ResourceRowId).ToDictionary(
            group => group.Key, group => (IReadOnlyList<AzureInventoryTagReadModel>)Array.AsReadOnly(group.ToArray()))));
        _propertiesByRowId = new(() => new ReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>>(Snapshot.Properties.GroupBy(property => property.ResourceRowId).ToDictionary(
            group => group.Key, group => (IReadOnlyList<AzureInventoryResourcePropertyReadModel>)Array.AsReadOnly(group.ToArray()))));
        _cloudResourceIdsByArmId = new(() => new ReadOnlyDictionary<string, Guid>(Snapshot.Resources
            .Where(resource => resource.CloudResourceId is Guid id && id != Guid.Empty)
            .ToDictionary(resource => resource.AzureResourceId, resource => resource.CloudResourceId!.Value,
                StringComparer.OrdinalIgnoreCase)));
        _resourceTypesByCloudResourceId = new(() => new ReadOnlyDictionary<Guid, string?>(Snapshot.Resources
            .Where(resource => resource.CloudResourceId is Guid id && id != Guid.Empty)
            .GroupBy(resource => resource.CloudResourceId!.Value)
            .ToDictionary(group => group.Key, group => (string?)group.First().ResourceType)));
    }

    public AzureInventorySnapshotDetailReadModel Snapshot { get; }

    /// <summary>Raw captured rows remain available to the scope-bound evidence coverage evaluator.</summary>
    public AzureInventorySnapshotDetailReadModel EvidenceSnapshot { get; }
    public IReadOnlyDictionary<string, AzureInventoryResourceRecord> ResourcesByArmId => _resourcesByArmId.Value;
    public IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>> TagsByResourceRowId => _tagsByRowId.Value;
    public IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>> PropertiesByResourceRowId => _propertiesByRowId.Value;
    public IReadOnlyDictionary<string, Guid> CloudResourceIdsByArmId => _cloudResourceIdsByArmId.Value;
    public IReadOnlyDictionary<Guid, string?> ResourceTypesByCloudResourceId => _resourceTypesByCloudResourceId.Value;
}
