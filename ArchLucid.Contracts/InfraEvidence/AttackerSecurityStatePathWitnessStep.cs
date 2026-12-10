using System.ComponentModel.DataAnnotations;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AttackerSecurityStatePathWitnessStep
{
    public string? ViaTransitionId
    {
        get;
        set;
    }

    [Required]
    public string NodeId
    {
        get;
        set;
    } = string.Empty;

    [Required]
    public string PrincipalId
    {
        get;
        set;
    } = string.Empty;

    public int Tick
    {
        get;
        set;
    }

    public int PermitUntilTick
    {
        get;
        set;
    }
}