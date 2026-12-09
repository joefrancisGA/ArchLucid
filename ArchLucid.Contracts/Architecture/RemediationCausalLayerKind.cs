namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-143 causal remediation layer labels (advisory; no execution approval).</summary>
public static class RemediationCausalLayerKind
{
    public const string Resource = "resource";

    public const string SharedModule = "sharedModule";

    public const string Guardrail = "guardrail";
}