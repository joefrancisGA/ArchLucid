namespace ArchLucid.Core.Configuration;

/// <summary>
///     Declares which Terraform leaves were applied for this host (<c>ArchLucid:Composition</c>).
/// </summary>
public sealed class ArchLucidCompositionOptions
{
    public const string SectionName = "ArchLucid:Composition";

    /// <summary>Relative repo paths (for example <c>infra/terraform-sql-failover</c>) bound to this deployment.</summary>
    public string[] BoundTerraformLeaves { get; set; } = [];
}