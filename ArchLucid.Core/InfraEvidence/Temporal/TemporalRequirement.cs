namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>One evidenced assertion that must be jointly compatible for a conclusion.</summary>
public sealed record TemporalRequirement(Guid ResourceId, string AssertionKey);