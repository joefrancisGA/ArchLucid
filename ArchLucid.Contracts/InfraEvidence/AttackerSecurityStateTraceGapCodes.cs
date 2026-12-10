namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-151 — canonical trace gap reason codes (evidentiary withholding, not exploitation claims).</summary>
public static class AttackerSecurityStateTraceGapCodes
{
    public const string PathHasNoHops = "path_has_no_hops";

    public const string InitialPrincipalUnresolved = "initial_principal_unresolved";

    /// <summary>FND-156 <c>coverage: false</c> analogue — local hop evidence present but whole-path coverage incomplete.</summary>
    public const string IncompleteLocalView = "incomplete_local_view";
}