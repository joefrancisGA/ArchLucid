namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>Independent enumeration outcomes for a single subscription capture.</summary>
public sealed record HostedAzurePolicyLinkCapture(
    string Scope, HostedAzurePolicyLinkList Exemptions, HostedAzurePolicyLinkList Enrollments);
