using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.TerraformAdvisory;

internal sealed record TerraformVerifiedSource(string SourceRevision, string ModuleInstanceAddress, string DeclarationAddress);
internal sealed record TerraformControlObservation(ProjectScopeKey Scope, Guid SnapshotId, string ResourceAddress,
    string ControlId, string Symptom, bool FromInheritedSetting, TerraformVerifiedSource? VerifiedSource);
internal sealed record TerraformSharedSourceGroup(string ControlId, string Symptom, TerraformVerifiedSource Source,
    IReadOnlyList<string> ResourceAddresses);

/// <summary>Group only independently resolved declarations from the same project snapshot.</summary>
internal static class TerraformSharedSourceAttribution
{
    internal static IReadOnlyList<TerraformSharedSourceGroup> FindSharedSources(
        ProjectScopeKey project, Guid snapshotId, IEnumerable<TerraformControlObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (snapshotId == Guid.Empty)
        {
            throw new ArgumentException("An exact project and snapshot are required.");
        }

        return observations
            .Where(row => row.Scope == project && row.SnapshotId == snapshotId
                && !string.IsNullOrWhiteSpace(row.ResourceAddress) && !string.IsNullOrWhiteSpace(row.ControlId))
            .GroupBy(row => (row.ControlId, row.ResourceAddress))
            .Select(group => group.Distinct().Take(2).ToArray())
            .Where(rows => rows.Length == 1 && rows[0].FromInheritedSetting
                && rows[0].VerifiedSource is { } source
                && !string.IsNullOrWhiteSpace(source.SourceRevision)
                && !string.IsNullOrWhiteSpace(source.ModuleInstanceAddress)
                && !string.IsNullOrWhiteSpace(source.DeclarationAddress))
            .Select(rows => rows[0])
            .GroupBy(row => (row.ControlId, row.Symptom, row.VerifiedSource))
            .Where(group => group.Count() >= 2 && !string.IsNullOrWhiteSpace(group.Key.Symptom))
            .OrderBy(group => group.Key.ControlId, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Symptom, StringComparer.Ordinal)
            .ThenBy(group => group.Key.VerifiedSource!.SourceRevision, StringComparer.Ordinal)
            .ThenBy(group => group.Key.VerifiedSource!.ModuleInstanceAddress, StringComparer.Ordinal)
            .ThenBy(group => group.Key.VerifiedSource!.DeclarationAddress, StringComparer.Ordinal)
            .Select(group => new TerraformSharedSourceGroup(group.Key.ControlId, group.Key.Symptom,
                group.Key.VerifiedSource!, group.Select(row => row.ResourceAddress).Order(StringComparer.Ordinal).ToArray()))
            .ToArray();
    }
}
