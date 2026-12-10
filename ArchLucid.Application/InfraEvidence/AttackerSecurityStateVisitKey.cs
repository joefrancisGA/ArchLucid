namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — security-relevant visit identity (node alone is insufficient).</summary>
internal readonly record struct AttackerSecurityStateVisitKey(
    string NodeId,
    string PrincipalId,
    int Tick,
    int PermitUntilTick);