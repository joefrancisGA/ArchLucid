namespace ArchLucid.Core.InfraEvidence;

/// <summary>Inventory property keys for trusted resource lifecycle evidence on semantic diffs.</summary>
public static class AzureInventoryTrustedLifecyclePropertyKeys
{
    /// <summary>
    /// Marks a confirmed delete-and-recreate at the same normalized ARM path with stable <c>CloudResourceId</c>.
    /// Requires trusted provenance and a lifecycle evidence reference; inventory absence alone is insufficient.
    /// </summary>
    public const string ConfirmedDeleteRecreate = "archlucid.lifecycle.confirmedDeleteRecreate";
}