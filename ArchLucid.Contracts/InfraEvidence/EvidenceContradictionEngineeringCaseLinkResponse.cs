namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Authorized engineering case linkage for a retained evidence-contradiction assessment pin.</summary>
public sealed record EvidenceContradictionEngineeringCaseLinkResponse(Guid? ReviewCaseId, string? EngineeringImpactsPath);