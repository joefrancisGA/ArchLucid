namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

public static class NsgChangeRemediationPatternKeys
{
    public static bool IsNsgChangePattern(string? patternKey) =>
        !string.IsNullOrWhiteSpace(patternKey)
        && patternKey.StartsWith("network.nsg", StringComparison.OrdinalIgnoreCase);
}