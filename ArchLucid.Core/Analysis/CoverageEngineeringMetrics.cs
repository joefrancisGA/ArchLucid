namespace ArchLucid.Core.Analysis;

/// <summary>Counts project-local, evidenced coverage gains separately from engineering notifications.</summary>
public sealed record CoverageEngineeringMetrics(int OpenCases, int VerifiedGains, int PendingImpacts, int RevalidatedImpacts);
