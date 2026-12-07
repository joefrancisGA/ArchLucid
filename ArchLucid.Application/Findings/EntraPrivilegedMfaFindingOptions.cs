namespace ArchLucid.Application.Findings;

/// <summary>Options for <see cref="EntraPrivilegedMfaFindingEngine" />.</summary>
public sealed class EntraPrivilegedMfaFindingOptions
{
    public const string SectionPath = "ArchLucid:Findings:EntraPrivilegedMfa";

    public bool Enabled
    {
        get;
        set;
    }
}