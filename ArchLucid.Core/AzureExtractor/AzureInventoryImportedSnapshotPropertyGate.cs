namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Imported inventory properties are not an authenticated runtime observation channel (inventory FND-188).
/// </summary>
public static class AzureInventoryImportedSnapshotPropertyGate
{
    public static bool IsAllowedPropertyKey(string resourceType, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceType);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string normalized = key.Trim();

        if (!normalized.Equals("runtime", StringComparison.OrdinalIgnoreCase)
            && !normalized.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!resourceType.Equals("Microsoft.Web/sites", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Equals("Microsoft.Web/sites/slots", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return key is "runtime.configured.linuxFxVersion" or "runtime.configured.windowsFxVersion"
            or "runtime.configured.javaVersion" or "runtime.configured.javaContainer"
            or "runtime.configured.javaContainerVersion" or "runtime.configured.netFrameworkVersion"
            or "runtime.configured.nodeVersion" or "runtime.configured.pythonVersion"
            or "runtime.configured.phpVersion" or "runtime.configured.powerShellVersion";
    }
}