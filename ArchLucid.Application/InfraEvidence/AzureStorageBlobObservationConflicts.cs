using ArchLucid.Core.Findings;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Recognizes incompatible values retained for one full Azure Storage account ID within one bound capture.</summary>
internal sealed class AzureStorageBlobObservationConflicts
{
    private const string StorageAccounts = "Microsoft.Storage/storageAccounts";
    private readonly Dictionary<string, bool> _blobObservations = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _blobConflicts = new(StringComparer.OrdinalIgnoreCase);

    internal void Observe(string identity, string type, bool value)
    {
        if (!string.Equals(type, StorageAccounts, StringComparison.OrdinalIgnoreCase)
            || !IsStorageAccountId(identity))
            return;

        // Multiple rows in a capture are contradictory evidence, not independent authority.
        string key = identity.Trim();

        if (!_blobObservations.TryAdd(key, value) && _blobObservations[key] != value)
            _blobConflicts.Add(key);
    }

    internal bool IsDisputed(string identity, string type) =>
        string.Equals(type, StorageAccounts, StringComparison.OrdinalIgnoreCase) && _blobConflicts.Contains(identity.Trim());

    internal Report Apply(Report report, CancellationToken cancellationToken)
    {
        if (!report.TrustworthyScope || _blobConflicts.Count == 0)
            return report;

        HashSet<string> emitted = new(StringComparer.OrdinalIgnoreCase);
        List<Cell> cells = [];

        foreach (Cell cell in report.Cells)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string key = cell.Resource.Id.Trim();

            if (!string.Equals(cell.Resource.Type, StorageAccounts, StringComparison.OrdinalIgnoreCase)
                || !_blobConflicts.Contains(key))
            {
                cells.Add(cell);
                continue;
            }

            if (emitted.Add(key))
                cells.Add(new(cell.Resource, DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess,
                    State.Partial, Reason.UnresolvedEvidenceConflict, null, null));

            if (cell.Reason != Reason.AmbiguousInventoryIdentity
                && cell.Dimension is not ("data-protection" or DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess))
            {
                // The disputed property does not invalidate independently evaluated dimensions.
                cells.Add(cell);
            }
        }

        return report with { Cells = cells.AsReadOnly() };
    }

    private static bool IsStorageAccountId(string value)
    {
        string[] parts = value.Trim().Split('/');

        return parts is [ "", var subscriptions, var subscription, var groups, var group, var providers,
            var provider, var kind, var account ]
            && subscriptions.Equals("subscriptions", StringComparison.OrdinalIgnoreCase)
            && groups.Equals("resourceGroups", StringComparison.OrdinalIgnoreCase)
            && providers.Equals("providers", StringComparison.OrdinalIgnoreCase)
            && provider.Equals("Microsoft.Storage", StringComparison.OrdinalIgnoreCase)
            && kind.Equals("storageAccounts", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(subscription) && !string.IsNullOrWhiteSpace(group)
            && !string.IsNullOrWhiteSpace(account);
    }

}
