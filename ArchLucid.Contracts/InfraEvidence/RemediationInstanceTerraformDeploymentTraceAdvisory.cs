namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-144 Terraform declaration/deployment/runtime lineage summary (advisory only).</summary>
public sealed class RemediationInstanceTerraformDeploymentTraceAdvisory
{
    public string? ModuleAddress
    {
        get;
        set;
    }

    public string? SourceRevision
    {
        get;
        set;
    }

    public bool MatchesDeploymentLineage
    {
        get;
        set;
    }

    public bool? DivergesFromIntent
    {
        get;
        set;
    }

    public bool? InventoryObservedAllowBlobPublicAccess
    {
        get;
        set;
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}