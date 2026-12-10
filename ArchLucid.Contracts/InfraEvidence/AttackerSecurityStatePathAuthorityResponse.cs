using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-155 — reporting authority derived from FND-153/154 feasibility (not exploitation authority).</summary>
public sealed class AttackerSecurityStatePathAuthorityResponse
{
    public int ContractVersion
    {
        get;
        set;
    } = AttackerSecurityStateContractVersion.Current;

    /// <summary>Use <see cref="AttackerSecurityStatePathFeasibilityGateKind" /> values.</summary>
    [Required]
    public string ReportingGate
    {
        get;
        set;
    } = AttackerSecurityStatePathFeasibilityGateKind.Withhold;

    [Required]
    public string PathFeasibilityStatus
    {
        get;
        set;
    } = AttackerSecurityStatePathFeasibilityStatusKind.Unknown;

    [Required]
    public string ReasonCode
    {
        get;
        set;
    } = string.Empty;

    public bool SearchComplete
    {
        get;
        set;
    }

    /// <summary>When true, confirmed-exposure and cut-point benefit must not be presented as authoritative.</summary>
    public bool SuppressAuthoritativeExposureClaims
    {
        get;
        set;
    } = true;

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}