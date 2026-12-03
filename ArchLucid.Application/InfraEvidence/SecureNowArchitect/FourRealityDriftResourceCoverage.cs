using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Collects real, scoped evaluations from the existing drift analyzer. Unvisited resources remain unverified.</summary>
internal sealed class FourRealityDriftResourceCoverage(AnalyticalCapabilityRegistry registry, Binding binding,
    AzureInventorySnapshotDetailReadModel inventory)
{
    internal static Guid ModuleBuildId => typeof(FourRealityDriftEngine).Module.ModuleVersionId;
    private readonly Engine _engine = new(FourRealityDriftEngine.CapabilityRelease, CloudProvider.Azure,
        FourRealityDriftAnalyticalCapability.InventorySnapshotSchema, ModuleBuildId);
    private readonly HashSet<Guid> _redactedRows = inventory.Properties.Where(row => row.IsRedacted)
        .Select(row => row.ResourceRowId).ToHashSet();
    private readonly Dictionary<string, Receipt> _receipts = new(StringComparer.OrdinalIgnoreCase);

    internal static FourRealityDriftResourceCoverage? TryCreate(AnalyticalCapabilityRegistry registry, ScopeContext scope,
        Guid snapshotId, AzureInventorySnapshotDetailReadModel snapshot)
    {
        var header = snapshot.Header;

        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty ||
            snapshotId == Guid.Empty || header.SnapshotId != snapshotId || header.TenantId != scope.TenantId ||
            header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId ||
            snapshot.Resources.Any(row => row.TenantId != scope.TenantId || row.SnapshotId != snapshotId))
            return null;

        var binding = new Binding(ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), snapshotId),
            SecureNowDependencyInputs.Evidence(header));
        return new(registry, binding, snapshot);
    }

    internal void Record(AzureInventoryResourceRecord resource, FourRealityAccessPosture observed, FourRealityAccessPosture terraform, FourRealityAccessPosture diagram,
        FourRealityAccessPosture historical, bool drift)
    {
        Dictionary<string, bool> available = new(StringComparer.Ordinal) { ["azure.scoped-inventory-resource"] = true };

        bool interpretedAccess = observed != FourRealityAccessPosture.Unknown && !_redactedRows.Contains(resource.ResourceRowId);

        if (interpretedAccess)
            available["azure.public-network-access-observed"] = true;

        if (terraform != FourRealityAccessPosture.Unknown)
            available["securenow.declared-access-posture"] = true;

        if (diagram != FourRealityAccessPosture.Unknown)
            available["securenow.diagram-access-posture"] = true;

        if (historical != FourRealityAccessPosture.Unknown)
            available["securenow.historical-access-posture"] = true;

        var observations = new AnalyticalCapability.Observations(new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            [FourRealityDriftAnalyticalCapability.SourceMembershipFact] = true,
        }, available);
        int comparable = available.Count - (interpretedAccess ? 2 : 1);
        // For public access, one public comparison does not eliminate drift against an unknown one.
        bool complete = interpretedAccess && comparable > 0
            && (drift || observed == FourRealityAccessPosture.Private || comparable == 3);
        var receipt = new Receipt(binding, _engine, resource.AzureResourceId, "network-exposure-drift", observations,
            complete ? Execution.Completed : Execution.Partial, complete ? drift ? 1 : 0 : null);
        // Every pass uses the same stable row and comparison inputs. Do not count duplicate path visits as more evaluations.
        _receipts.TryAdd(resource.AzureResourceId, receipt);
    }

    internal (bool HasGap, ResourceAnalysisCoverageDetail? Detail) Assess(CancellationToken cancellationToken)
    {
        // The snapshot owns the observed properties and known relationships. This projection never prunes its input.
        var capture = inventory.Header.CaptureStatus switch
        {
            AzureInventoryCaptureStatus.Failed => Capture.Failed,
            AzureInventoryCaptureStatus.Partial => Capture.Partial,
            AzureInventoryCaptureStatus.Succeeded when inventory.Header is
                { ErrorCount: 0, WarningCount: 0, CompletenessScore: 1m, ContentHashSha256.Length: 32, CapturedUtc: not null } => Capture.Complete,
            AzureInventoryCaptureStatus.Succeeded => Capture.Partial,
            _ => Capture.Unknown,
        };
        var resources = inventory.Resources.Select(row => new Resource(row.AzureResourceId, row.ResourceType)).ToArray();
        Report evaluated = new ResourceAnalysisCoverageEvaluator(registry).Assess(binding, new(binding, capture, resources), _engine,
            _receipts.Values, cancellationToken);

        if (!evaluated.TrustworthyScope || capture is not (Capture.Complete or Capture.Partial))
            return (evaluated.HasGap, ResourceAnalysisCoverageProjection.Create(evaluated));

        // Use retained resource/property rows from this bound snapshot. Do not consult newer inventory or external sources.
        AzureStorageBlobObservationConflicts conflicts = new();
        var observedValues = inventory.Properties.Where(property => !property.IsRedacted
                && string.Equals(property.PropertyKey, DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess,
                    StringComparison.OrdinalIgnoreCase))
            .ToLookup(property => property.ResourceRowId);

        foreach (var resource in inventory.Resources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var observation in observedValues[resource.ResourceRowId])
            {
                if (bool.TryParse(observation.PropertyValue, out bool value))
                    conflicts.Observe(resource.AzureResourceId, resource.ResourceType, value);
            }
        }

        var assessed = conflicts.Apply(evaluated, cancellationToken);
        var detail = ResourceAnalysisCoverageProjection.Create(assessed);
        if (detail is null || inventory.Header.ContentHashSha256 is not { Length: 32 })
            return (assessed.HasGap, detail);

        var visibleConflicts = detail.Rows
            .Where(row => row.Reason == AuthorityAnalysisCoverage.EvidenceConflictReasonCode
                && row.Dimension == DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess)
            .Select(row => row.ResourceId.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (visibleConflicts.Count == 0)
            return (assessed.HasGap, detail);

        // Only retain locators for canonical conflicts included in the bounded projection.
        Dictionary<string, (Guid True, Guid False)> locators = new(StringComparer.OrdinalIgnoreCase);
        foreach (var resource in inventory.Resources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string identity = resource.AzureResourceId.Trim();
            if (!visibleConflicts.Contains(identity)
                || !string.Equals(resource.ResourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (var observation in observedValues[resource.ResourceRowId])
            {
                if (observation.PropertyRowId == Guid.Empty || !bool.TryParse(observation.PropertyValue, out bool value))
                    continue;

                var pair = locators.GetValueOrDefault(identity);
                if (value)
                    pair.True = Choose(pair.True, observation.PropertyRowId);
                else
                    pair.False = Choose(pair.False, observation.PropertyRowId);
                locators[identity] = pair;
            }
        }

        return (assessed.HasGap, detail with
        {
            Rows = detail.Rows.Select(row =>
            {
                if (row.Reason != AuthorityAnalysisCoverage.EvidenceConflictReasonCode
                    || row.Dimension != DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess
                    || !locators.TryGetValue(row.ResourceId.Trim(), out var pair)
                    || pair.True == Guid.Empty || pair.False == Guid.Empty || pair.True == pair.False)
                    return row;

                return row with { AzureStorageConflict = new(pair.True, pair.False) };
            }).ToArray(),
        });
    }

    private static Guid Choose(Guid retained, Guid candidate) =>
        retained == Guid.Empty || candidate.CompareTo(retained) < 0 ? candidate : retained;
}
