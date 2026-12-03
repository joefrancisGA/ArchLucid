using ArchLucid.Core.Findings;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Recognizes incompatible values retained for one full Azure Storage account ID within one bound capture.</summary>
internal sealed class AzureStorageBlobObservationConflicts
{
    private const string StorageAccounts = "Microsoft.Storage/storageAccounts";
    private readonly Dictionary<string, CaptureObservation> _blobObservations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CaptureConflict> _blobConflicts = new(StringComparer.OrdinalIgnoreCase);

    internal readonly record struct CaptureObservation(bool Value, int? RowIndex);
    internal readonly record struct CaptureConflict(CaptureObservation First, CaptureObservation Second);

    internal IReadOnlyDictionary<string, CaptureConflict> RecordedConflicts => _blobConflicts;

    internal void Observe(string identity, string type, bool value, int? rowIndex = null)
    {
        if (!string.Equals(type, StorageAccounts, StringComparison.OrdinalIgnoreCase)
            || !IsStorageAccountId(identity))
            return;

        // Multiple rows in a capture are contradictory evidence, not independent authority.
        string key = identity.Trim();

        var observation = new CaptureObservation(value, rowIndex);
        if (!_blobObservations.TryAdd(key, observation) && _blobObservations[key].Value != value)
            _blobConflicts.TryAdd(key, new(_blobObservations[key], observation));
    }

    internal bool IsDisputed(string identity, string type) =>
        string.Equals(type, StorageAccounts, StringComparison.OrdinalIgnoreCase) && _blobConflicts.ContainsKey(identity.Trim());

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
                || !_blobConflicts.ContainsKey(key))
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
