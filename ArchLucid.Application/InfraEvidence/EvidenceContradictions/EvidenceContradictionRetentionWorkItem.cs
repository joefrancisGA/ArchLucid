using ArchLucid.Contracts.Findings;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>One material scoped reconciliation dispute queued for AssessAndRetain during authority findings.</summary>
public sealed record EvidenceContradictionRetentionWorkItem(
    Reconciliation.Request Request,
    IReadOnlyList<Reconciliation.VersionedAssertion> Evidence,
    FindingSeverity PlausibleSeverity,
    ConsequenceMateriality Materiality,
    EvidenceContradictionReporter.EvidencePin Pin);